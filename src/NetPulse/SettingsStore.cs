using System;
using System.IO;
using System.Text.Json;

namespace NetPulse;

/// <summary>Tiny JSON-backed settings file under %LOCALAPPDATA%\NetPulse.</summary>
public sealed class SettingsStore
{
    private sealed class Model
    {
        public bool StartElevated { get; set; }
        public bool StartMinimized { get; set; }
        public bool MinimizeToTray { get; set; } = true;
        public bool AutoStart { get; set; }
        public int RetentionDays { get; set; } = 30;
    }

    private readonly string _path;
    private Model _model = new();

    public SettingsStore()
    {
        Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NetPulse");
        Directory.CreateDirectory(Root);
        _path = Path.Combine(Root, "settings.json");
        Load();
    }

    public string Root { get; }
    public string DatabasePath => Path.Combine(Root, "netpulse.db");

    public bool StartElevated
    {
        get => _model.StartElevated;
        set { _model.StartElevated = value; Save(); }
    }

    public bool StartMinimized
    {
        get => _model.StartMinimized;
        set { _model.StartMinimized = value; Save(); }
    }

    public bool MinimizeToTray
    {
        get => _model.MinimizeToTray;
        set { _model.MinimizeToTray = value; Save(); }
    }

    public bool AutoStart
    {
        get => _model.AutoStart;
        set { _model.AutoStart = value; ApplyAutoStart(value); Save(); }
    }

    public int RetentionDays
    {
        get => _model.RetentionDays;
        set { _model.RetentionDays = Math.Clamp(value, 1, 3650); Save(); }
    }

    private void Load()
    {
        try
        {
            if (File.Exists(_path))
            {
                var model = JsonSerializer.Deserialize<Model>(File.ReadAllText(_path));
                if (model != null) _model = model;
            }
        }
        catch
        {
            _model = new Model();
        }
    }

    public void Save()
    {
        try
        {
            File.WriteAllText(_path, JsonSerializer.Serialize(_model, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }

    private static void ApplyAutoStart(bool enabled)
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Run", writable: true);
            if (key == null) return;
            string? exe = Environment.ProcessPath;
            if (enabled && !string.IsNullOrEmpty(exe))
            {
                key.SetValue("NetPulse", "\"" + exe + "\" --elevated --minimized");
            }
            else
            {
                key.DeleteValue("NetPulse", throwOnMissingValue: false);
            }
        }
        catch { }
    }
}
