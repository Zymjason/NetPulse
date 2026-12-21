using System;

namespace NetPulse.Views;

/// <summary>
/// Keeps a reference to the main window for the child views without exposing an
/// `App.Main` member (that name clashes with the generated WPF entry point).
/// </summary>
public sealed class ViewBridge
{
    public System.Windows.Window? MainWindow { get; set; }

    public bool IsStandardMode => App.Instance.Traffic.Mode == Services.CollectionMode.Standard;

    public void RefreshTotals() => (MainWindow as NetPulse.MainWindow)?.LivePanel.RefreshTotals();

    public void ShowMainWindow() => (MainWindow as NetPulse.MainWindow)?.ShowFromTray();

    public void CloseForReal() => (MainWindow as NetPulse.MainWindow)?.CloseForReal();
}
