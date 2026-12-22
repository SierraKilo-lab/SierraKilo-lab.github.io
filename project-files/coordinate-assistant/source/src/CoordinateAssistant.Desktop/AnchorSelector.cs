using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media;
using CoordinateAssistant.Core;

namespace CoordinateAssistant.Desktop;
public sealed class AnchorSelector : UserControl
{
    private readonly RadioButton[] buttons = new RadioButton[9];
    private static readonly string[] Labels = ["左上", "上中央", "右上", "左中央", "中央", "右中央", "左下", "下中央", "右下"];
    public static string Label(AnchorPosition anchor) => Labels[(int)anchor];
    public static readonly DependencyProperty SelectedProperty = DependencyProperty.Register(nameof(Selected), typeof(AnchorPosition), typeof(AnchorSelector), new FrameworkPropertyMetadata(AnchorPosition.TopLeft, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, (d, _) => ((AnchorSelector)d).Refresh()));
    public AnchorPosition Selected { get => (AnchorPosition)GetValue(SelectedProperty); set => SetValue(SelectedProperty, value); }
    public AnchorSelector()
    {
        var grid = new UniformGrid { Rows = 3, Columns = 3 }; var group = Guid.NewGuid().ToString();
        for (int i = 0; i < 9; i++)
        {
            int index = i;
            var button = new RadioButton { GroupName = group, Content = Labels[i], ToolTip = Labels[i], Margin = new Thickness(2), Padding = new Thickness(5), MinHeight = 27, HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center };
            button.SetResourceReference(ForegroundProperty, "TextBrush"); button.SetResourceReference(StyleProperty, "AnchorRadio");
            AutomationProperties.SetName(button, Labels[i]);
            button.Checked += (_, _) => SetCurrentValue(SelectedProperty, (AnchorPosition)index);
            button.PreviewKeyDown += (_, e) =>
            {
                int row = (int)Selected / 3, col = (int)Selected % 3;
                switch (e.Key) { case Key.Left: col = Math.Max(0, col - 1); break; case Key.Right: col = Math.Min(2, col + 1); break; case Key.Up: row = Math.Max(0, row - 1); break; case Key.Down: row = Math.Min(2, row + 1); break; default: return; }
                SetCurrentValue(SelectedProperty, (AnchorPosition)(row * 3 + col)); buttons[row * 3 + col].Focus(); e.Handled = true;
            };
            buttons[i] = button; grid.Children.Add(button);
        }
        Content = grid; Refresh();
    }
    private void Refresh()
    {
        for (int i = 0; i < 9; i++) if (buttons[i] != null) { buttons[i].IsChecked = i == (int)Selected; buttons[i].FontWeight = i == (int)Selected ? FontWeights.Bold : FontWeights.Normal; }
    }
}
