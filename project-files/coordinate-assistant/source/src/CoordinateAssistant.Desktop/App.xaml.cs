using System;
using System.Windows;
using Microsoft.Win32;

namespace CoordinateAssistant.Desktop;
public partial class App : Application
{
    public const string ProductName = "Coordinate Assistant";
    public static string ThemeName { get; private set; } = "System";
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        SystemEvents.UserPreferenceChanged += PreferenceChanged;
    }
    protected override void OnExit(ExitEventArgs e) { SystemEvents.UserPreferenceChanged -= PreferenceChanged; base.OnExit(e); }
    private void PreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (ThemeName == "System") Dispatcher.BeginInvoke(() => ApplyTheme("System"));
    }
    public static void ApplyTheme(string theme)
    {
        ThemeName = theme;
        bool dark = theme == "Dark";
        if (theme == "System")
        {
            try { dark = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is int v && v == 0; }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException) { System.Diagnostics.Trace.WriteLine(ex); }
        }
        Set("BackgroundBrush", dark ? "#151C28" : "#F3F5F8"); Set("SurfaceBrush", dark ? "#222D3D" : "#FFFFFF");
        Set("TextBrush", dark ? "#EDF3FF" : "#17253B"); Set("BorderBrush", dark ? "#65748A" : "#BAC5D4");
    }
    private static void Set(string key, string color) => Current.Resources[key] = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(color));
}
