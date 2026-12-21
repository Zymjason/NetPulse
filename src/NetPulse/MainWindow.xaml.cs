using System;
using System.Linq;
using System.Windows;
using NetPulse.Native;
using NetPulse.Services;
using NetPulse.Views;
using SelectionChangedEventArgs = System.Windows.Controls.SelectionChangedEventArgs;
using TextChangedEventArgs = System.Windows.Controls.TextChangedEventArgs;
using UserControl = System.Windows.Controls.UserControl;
using ComboBoxItem = System.Windows.Controls.ComboBoxItem;
using MessageBox = System.Windows.MessageBox;
using MessageBoxButton = System.Windows.MessageBoxButton;
using MessageBoxImage = System.Windows.MessageBoxImage;
using MessageBoxResult = System.Windows.MessageBoxResult;

namespace NetPulse;

public partial class MainWindow : Window
{
    private bool _reallyClosing;
    private long _tick;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        StateChanged += OnStateChanged;
        Closing += OnClosing;
        Activated += (_, _) => UpdateModeCard();
    }

    /// <summary>Live view (declared in XAML).</summary>
    public Views.LiveView LivePanelControl => LivePanel;

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var handle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        Native.WindowTheme.ApplyDark(handle);
        VersionText.Text = "v" + (typeof(MainWindow).Assembly.GetName().Version?.ToString(3) ?? "1.0.0");
        LivePanel.Bind(App.Instance.Traffic);
        StatsPanel.Store = App.Instance.Store;
        ReportsPanel.Store = App.Instance.Store;
        SettingsPanel.Settings = App.Instance.Settings;
        SettingsPanel.OnRestartRequested += RestartWithMode;

        App.Instance.Traffic.Sample += OnSample;
        App.Instance.Traffic.StatusChanged += OnStatus;
        UpdateModeCard();
        StatsPanel.RefreshAll();
        FooterText.Text = "数据目录：" + App.Instance.Settings.Root;
    }

    private void OnSample(object? sender, SampleSnapshot snapshot)
    {
        Dispatcher.BeginInvoke(() =>
        {
            LivePanel.Apply(snapshot);
            if (++_tick % 2 == 0)
            {
                App.Instance.UpdateTrayText($"NetPulse  ↓{ByteFormat.Speed(snapshot.TotalRx)}  ↑{ByteFormat.Speed(snapshot.TotalTx)}");
            }
        });
    }

    private void OnStatus(object? sender, string message)
    {
        Dispatcher.BeginInvoke(() =>
        {
            FooterText.Text = message;
            UpdateModeCard();
        });
    }

    private void UpdateModeCard()
    {
        var traffic = App.Instance.Traffic;
        bool admin = Elevation.IsAdministrator();
        if (traffic.Mode == CollectionMode.Enhanced)
        {
            ModeTitle.Text = "增强模式 · ETW";
            ModeTitle.Foreground = (System.Windows.Media.Brush)FindResource("TxBrush");
            ModeDetail.Text = "内核网络跟踪运行中，字节数精确到进程。";
            ElevateButton.Visibility = Visibility.Collapsed;
            StatusText.Text = traffic.IsPaused ? "已暂停" : "增强采集";
        }
        else
        {
            ModeTitle.Text = "标准模式";
            ModeTitle.Foreground = (System.Windows.Media.Brush)FindResource("AccentBrush");
            ModeDetail.Text = admin
                ? "已在管理员权限下运行；点击下方按钮启用 ETW 精确采集。"
                : "按进程估算流量，无需管理员权限。升级为增强模式可获得精确字节数。";
            ElevateButton.Visibility = Visibility.Visible;
            StatusText.Text = traffic.IsPaused ? "已暂停" : "采集中";
        }
        StatusDot.Fill = (System.Windows.Media.Brush)FindResource(traffic.IsPaused ? "AccentBrush" : "TxBrush");
        PauseButton.Content = traffic.IsPaused ? "继续" : "暂停";
    }

    internal void ShowFromTray()
    {
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        UpdateModeCard();
    }

    internal void CloseForReal()
    {
        _reallyClosing = true;
        Close();
    }

    private void OnElevateClick(object sender, RoutedEventArgs e) => RestartWithMode(CollectionMode.Enhanced);

    private void RestartWithMode(CollectionMode mode)
    {
        if (mode == CollectionMode.Enhanced && !Elevation.IsAdministrator())
        {
            var result = MessageBox.Show(this,
                "增强模式需要管理员权限，将以内核网络跟踪（ETW）精确统计每个进程的上传/下载流量。\n\n是否以管理员身份重新启动 NetPulse？",
                "切换到增强模式", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes) return;
            try
            {
                App.Instance.Settings.StartElevated = true;
                Elevation.RelaunchElevated("--elevated");
                CloseForReal();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "无法以管理员身份启动：" + ex.Message, "NetPulse", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            return;
        }

        App.Instance.Settings.StartElevated = mode == CollectionMode.Enhanced && Elevation.IsAdministrator();
        App.Instance.Traffic.Restart(mode);
        UpdateModeCard();
        FooterText.Text = mode == CollectionMode.Enhanced ? "已切换到增强模式（ETW 精确统计）" : "已切换到标准模式";
    }

    private void OnPauseClick(object sender, RoutedEventArgs e)
    {
        App.Instance.Traffic.TogglePause();
        UpdateModeCard();
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private void OnStateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized && App.Instance.Settings.MinimizeToTray)
        {
            Hide();
        }
    }

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_reallyClosing && App.Instance.Settings.MinimizeToTray)
        {
            e.Cancel = true;
            Hide();
            return;
        }
        _reallyClosing = true;
    }

    private void OnNavChanged(object sender, RoutedEventArgs e)
    {
        if (LivePanel == null) return;
        LivePanel.Visibility = NavLive.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        StatsPanel.Visibility = NavStats.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        ReportsPanel.Visibility = NavReports.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        SettingsPanel.Visibility = NavSettings.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;

        if (NavLive.IsChecked == true) { PageTitle.Text = "实时监控"; PageSubtitle.Text = "按进程统计上传与下载流量"; }
        else if (NavStats.IsChecked == true) { PageTitle.Text = "流量统计"; PageSubtitle.Text = "按日 / 月查看各进程用量排名"; StatsPanel.RefreshAll(); }
        else if (NavReports.IsChecked == true) { PageTitle.Text = "报告导出"; PageSubtitle.Text = "导出 CSV / HTML / JSON 统计报告"; ReportsPanel.RefreshPreview(); }
        else { PageTitle.Text = "设置"; PageSubtitle.Text = "采集模式、历史保留与启动选项"; }
    }
}
