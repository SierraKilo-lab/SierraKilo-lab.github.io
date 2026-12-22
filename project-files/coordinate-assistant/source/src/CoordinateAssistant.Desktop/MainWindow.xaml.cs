using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace CoordinateAssistant.Desktop;
public partial class MainWindow : Window
{
    private readonly MainViewModel model;
    public MainWindow()
    {
        InitializeComponent(); model = new(); DataContext = model; Preview.Model = model;
        Title = App.ProductName;
        var settings = model.Settings;
        Width = FiniteClamp(settings.Width, 780, 3000, 1020); Height = FiniteClamp(settings.Height, 620, 2200, 850);
        Left = double.IsFinite(settings.Left) ? settings.Left : 100; Top = double.IsFinite(settings.Top) ? settings.Top : 80;
        SourceInitialized += (_, _) => RestoreVisiblePosition();
        Loaded += (_, _) => { if (settings.Maximized) WindowState = WindowState.Maximized; };
        Closing += (_, _) => Persist();
        PreviewKeyDown += HandleShortcut;
    }
    private static double FiniteClamp(double value, double min, double max, double fallback) => double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;
    private void RestoreVisiblePosition()
    {
        // Monitor APIs expose physical pixels; convert all work areas using this window's DPI.
        var dpi = VisualTreeHelper.GetDpi(this);
        var areas = MonitorAreas.GetWorkAreas(dpi);
        var window = new Rect(Left, Top, Width, Height);
        var area = areas.FirstOrDefault(a => a.Contains(new Point(window.Left + 40, window.Top + 15)));
        if (area.IsEmpty || area.Width == 0) area = areas[0];
        Width = Math.Min(Width, area.Width); Height = Math.Min(Height, area.Height);
        Left = Math.Clamp(Left, area.Left, Math.Max(area.Left, area.Right - Width)); Top = Math.Clamp(Top, area.Top, Math.Max(area.Top, area.Bottom - Height));
    }
    private void Persist()
    {
        var bounds = WindowState == WindowState.Normal ? new Rect(Left, Top, ActualWidth, ActualHeight) : RestoreBounds;
        model.Settings.Left = bounds.Left; model.Settings.Top = bounds.Top; model.Settings.Width = bounds.Width; model.Settings.Height = bounds.Height;
        model.Settings.Maximized = WindowState == WindowState.Maximized; model.SaveSettings();
        if (model.Status.StartsWith("保存できません", StringComparison.Ordinal)) MessageBox.Show(this, model.Status, App.ProductName, MessageBoxButton.OK, MessageBoxImage.Warning);
    }
    private void FitClick(object sender, RoutedEventArgs e) => Preview.ResetView();
    private void HandleShortcut(object sender, KeyEventArgs e)
    {
        var modifiers = Keyboard.Modifiers;
        if (modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && e.Key == Key.C) { if (model.CopyBothCommand.CanExecute(null)) model.CopyBothCommand.Execute(null); e.Handled = true; return; }
        if (modifiers == ModifierKeys.Control)
        {
            switch (e.Key)
            {
                case Key.L: FindTextBox(ReferenceXContent)?.Focus(); e.Handled = true; return;
                case Key.R: model.ResetCommand.Execute(null); break;
                case Key.H: model.ToggleHistoryCommand.Execute(null); break;
                case Key.S: if (model.SaveHistoryCommand.CanExecute(null)) model.SaveHistoryCommand.Execute(null); break;
                default: return;
            }
            e.Handled = true;
        }
        else if (modifiers == ModifierKeys.None)
        {
            switch (e.Key) { case Key.F2: model.Mode = 1 - model.Mode; break; case Key.F3: model.System = 1 - model.System; break; case Key.F4: model.AlwaysOnTop = !model.AlwaysOnTop; break; default: return; }
            e.Handled = true;
        }
    }
    private static TextBox? FindTextBox(DependencyObject root)
    {
        if (root is TextBox box) return box;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++) { var child = FindTextBox(VisualTreeHelper.GetChild(root, i)); if (child != null) return child; }
        return null;
    }
}
