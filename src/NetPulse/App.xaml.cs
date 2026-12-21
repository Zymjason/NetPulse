using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using NetPulse.Data;
using NetPulse.Services;
using NetPulse.Views;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;
using MessageBoxButton = System.Windows.MessageBoxButton;
using MessageBoxImage = System.Windows.MessageBoxImage;
using StartupEventArgs = System.Windows.StartupEventArgs;
using ExitEventArgs = System.Windows.ExitEventArgs;
using DispatcherUnhandledExceptionEventArgs = System.Windows.Threading.DispatcherUnhandledExceptionEventArgs;

namespace NetPulse;

/// <summary>Application entry point: wires up storage, sampling, tray integration and the main window.</summary>
public partial class App : Application
{
    public static App Instance => (App)Current;

    public SettingsStore Settings { get; private set; } = null!;
    public Database Db { get; private set; } = null!;
    public TrafficStore Store { get; private set; } = null!;
    public TrafficService Traffic { get; private set; } = null!;
    public Views.ViewBridge Bridge { get; private set; } = new();

    private System.Windows.Forms.NotifyIcon? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Log($"===== session start pid={Environment.ProcessId} args=[{string.Join(" ", e.Args)}] admin={Native.Elevation.IsAdministrator()} ----");
        DispatcherUnhandledException += OnUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) => Log("fatal: " + (args.ExceptionObject as Exception));

        Settings = new SettingsStore();
        Log("settings loaded: " + Settings.Root);

        // A locked or half-written database must never stop the app: fall back to a fresh file.
        Database? db = TryOpenDatabase(Settings.DatabasePath);
        if (db == null)
        {
            db = TryOpenDatabase(Path.Combine(Settings.Root, "netpulse-" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".db"));
        }
        if (db == null)
        {
            db = TryOpenDatabase(Path.Combine(Path.GetTempPath(), "netpulse.db"));
        }
        Db = db ?? throw new InvalidOperationException("无法打开本地数据库，NetPulse 需要写入 " + Settings.Root);
        Store = new TrafficStore(Db);
        Log("database ready: " + Settings.DatabasePath);

        Traffic = new TrafficService();
        Traffic.AttachStore(Store);

        try
        {
            Store.PurgeOlderThan(DateTime.Now.AddDays(-Settings.RetentionDays));
        }
        catch (Exception ex)
        {
            Log("purge failed: " + ex.Message);
        }

        bool forceElevated = e.Args.Any(a => a.Equals("--elevated", StringComparison.OrdinalIgnoreCase));
        bool wantEnhanced = forceElevated || Settings.StartElevated;
        if (wantEnhanced && Native.Elevation.IsAdministrator())
        {
            Traffic.StartEnhanced();
        }
        else
        {
            // Not elevated (or UAC denied): the standard estimator keeps working without permissions.
            Traffic.StartStandard();
        }
        Traffic.Start();

        var window = new MainWindow();
        MainWindow = window;
        Bridge.MainWindow = window;
        window.Show();
        InitTray();
        Log("window shown; traffic mode=" + Traffic.Mode + " state=" + Traffic.EtwState);

        if (Settings.StartMinimized && e.Args.Any(a => a == "--minimized"))
        {
            window.WindowState = WindowState.Minimized;
            window.Hide();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _tray = null;
        try { Traffic?.Dispose(); } catch { }
        try { Db?.Dispose(); } catch { }
        base.OnExit(e);
    }

    /// <summary>Tray icon keeps the app alive while the window is hidden.</summary>
    private void InitTray()
    {
        try
        {
            _tray = new System.Windows.Forms.NotifyIcon
            {
                Text = "NetPulse 流量监控",
                Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? System.Drawing.SystemIcons.Application,
                Visible = true,
            };
            var menu = new System.Windows.Forms.ContextMenuStrip();
            menu.Items.Add("显示主窗口", null, (_, _) => Bridge.ShowMainWindow());
            menu.Items.Add("暂停 / 继续采集", null, (_, _) => Traffic.TogglePause());
            menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
            menu.Items.Add("退出 NetPulse", null, (_, _) => Bridge.CloseForReal());
            _tray.ContextMenuStrip = menu;
            _tray.DoubleClick += (_, _) => Bridge.ShowMainWindow();
        }
        catch (Exception ex)
        {
            Log("tray init failed: " + ex.Message);
            _tray = null;
        }
    }

    /// <summary>Updates the tray tooltip with the current throughput.</summary>
    public void UpdateTrayText(string text)
    {
        if (_tray == null) return;
        try
        {
            _tray.Text = text.Length > 63 ? text[..63] : text;
        }
        catch { }
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log("unhandled: " + e.Exception);
        MessageBox.Show("发生未处理的错误：\n" + e.Exception.Message, "NetPulse", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }

    private static Database? TryOpenDatabase(string path)
    {
        try
        {
            var db = new Database(path);
            Log("opened database " + path);
            return db;
        }
        catch (Exception ex)
        {
            Log("open failed for " + path + ": " + ex.Message);
            return null;
        }
    }

    internal static void Log(string message)
    {
        Console.Error.WriteLine("[NetPulse] " + message);
        try
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NetPulse");
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "netpulse.log"), $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}");
        }
        catch { }
    }
}
