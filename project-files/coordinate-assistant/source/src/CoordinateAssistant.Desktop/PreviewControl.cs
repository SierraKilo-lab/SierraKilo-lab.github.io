using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using CoordinateAssistant.Core;

namespace CoordinateAssistant.Desktop;
/// <summary>Transforms decimal world positions into local drawing coordinates; never feeds rendering values back to the engine.</summary>
public sealed class PreviewControl : FrameworkElement
{
    private MainViewModel? model;
    private double zoom = 1;
    private Vector pan;
    private Point? drag;
    public MainViewModel? Model
    {
        get => model;
        set { if (model != null) model.PreviewChanged -= ResetView; model = value; if (model != null) model.PreviewChanged += ResetView; ResetView(); }
    }
    public PreviewControl()
    {
        ClipToBounds = true; Focusable = true; MinHeight = 220;
        MouseWheel += (_, e) => { zoom = Math.Clamp(zoom * (e.Delta > 0 ? 1.2 : 1 / 1.2), 0.01, 1000); InvalidateVisual(); e.Handled = true; };
        MouseLeftButtonDown += (_, e) => { Focus(); drag = e.GetPosition(this); CaptureMouse(); Cursor = Cursors.SizeAll; };
        MouseMove += (_, e) => { if (drag is Point previous) { var current = e.GetPosition(this); pan += current - previous; drag = current; InvalidateVisual(); } };
        MouseLeftButtonUp += (_, _) => { drag = null; ReleaseMouseCapture(); Cursor = Cursors.Arrow; };
        LostMouseCapture += (_, _) => { drag = null; Cursor = Cursors.Arrow; };
        SizeChanged += (_, _) => InvalidateVisual();
    }
    public void ResetView() { zoom = 1; pan = default; InvalidateVisual(); }
    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        var surface = (Brush)FindResource("SurfaceBrush"); var ink = (Brush)FindResource("TextBrush"); var border = (Brush)FindResource("BorderBrush");
        dc.DrawRectangle(surface, new Pen(border, 1), new Rect(RenderSize));
        DrawText(dc, "LIVE PREVIEW", new(16, 12), ink, 12);
        if (model?.IsValid != true || model.CurrentRequest == null || model.CurrentPoint == null)
        { DrawText(dc, "有効な数値を入力すると表示されます", new(18, 72), ink, 13); return; }
        try { RenderGeometry(dc, ink); }
        catch (Exception ex) when (ex is OverflowException or ArgumentException or InvalidOperationException)
        {
            DrawText(dc, "プレビューの描画範囲を超えています。\n計算結果は有効です。", new(18, 80), ink, 13);
        }
        DrawText(dc, "ホイール: 拡大・縮小  /  ドラッグ: 移動", new(16, Math.Max(30, ActualHeight - 26)), ink, 11);
    }
    private void RenderGeometry(DrawingContext dc, Brush ink)
    {
        var request = model!.CurrentRequest!; var result = model.CurrentPoint!; int sy = Calculator.YSign(request.CoordinateSystem);
        var origin = request.Reference.Position;
        // Decimal subtraction preserves small distances at very large absolute positions.
        Point Local(Point2D p) => new((double)(p.X - origin.X), (double)(p.Y - origin.Y) * sy);
        var referenceTop = Local(result.ReferenceTopLeft);
        var reference = new Rect(referenceTop, new Size((double)request.Reference.Size.Width, (double)request.Reference.Size.Height));
        Rect? placement = null;
        if (model.CurrentPlacement is { } placed)
        {
            Numeric.Parse(model.PlacementWidth.Text, out var w); Numeric.Parse(model.PlacementHeight.Text, out var h);
            placement = new Rect(Local(placed.PlacementTopLeft), new Size((double)w, (double)h));
        }
        var points = new List<Point> { Local(origin), Local(result.AnchorPoint), Local(result.TargetPoint) };
        if (model.CurrentPlacement != null) points.Add(Local(model.CurrentPlacement.ResultPoint));
        var bounds = reference; if (placement != null) bounds.Union(placement.Value); foreach (var p in points) bounds.Union(p);
        double scale = Math.Min(Math.Max(1, ActualWidth - 100) / Math.Max(bounds.Width, 1e-100), Math.Max(1, ActualHeight - 125) / Math.Max(bounds.Height, 1e-100)) * zoom;
        if (!double.IsFinite(scale) || scale <= 0) throw new InvalidOperationException();
        Point Map(Point p) => new(ActualWidth / 2 + (p.X - bounds.Left - bounds.Width / 2) * scale + pan.X, (ActualHeight - 45) / 2 + (p.Y - bounds.Top - bounds.Height / 2) * scale + pan.Y);
        Rect MapRect(Rect r) => new(Map(r.TopLeft), new Size(r.Width * scale, r.Height * scale));
        var blue = Brushes.CornflowerBlue; var orange = Brushes.DarkOrange;
        void Rectangle(Rect r, Brush color)
        {
            var screen = MapRect(r); var pen = new Pen(color, 1.7); dc.DrawRectangle(null, pen, screen);
            var centerPen = new Pen(color, 0.6) { DashStyle = DashStyles.Dash };
            dc.DrawLine(centerPen, new(screen.Left, screen.Top + screen.Height / 2), new(screen.Right, screen.Top + screen.Height / 2));
            dc.DrawLine(centerPen, new(screen.Left + screen.Width / 2, screen.Top), new(screen.Left + screen.Width / 2, screen.Bottom));
        }
        Rectangle(reference, blue); if (placement != null) Rectangle(placement.Value, orange);
        var before = Map(Local(result.AnchorPoint)); var after = Map(Local(result.TargetPoint));
        dc.DrawLine(new Pen(Brushes.MediumPurple, 2) { DashStyle = DashStyles.Dash }, before, after);
        // Concentric, distinct outlines preserve all roles even when anchor locations coincide.
        void Marker(Point2D p, Brush color, double radius, int role, bool square = false)
        {
            var screen = Map(Local(p)); var pen = new Pen(color, 2);
            if (square) dc.DrawRectangle(null, pen, new(screen.X - radius, screen.Y - radius, radius * 2, radius * 2));
            else dc.DrawEllipse(null, pen, screen, radius, radius);
            DrawText(dc, role.ToString(CultureInfo.InvariantCulture), new(screen.X + 12, screen.Y - 25 + role * 13), color, 11);
        }
        Marker(origin, blue, 4, 1); Marker(result.AnchorPoint, Brushes.MediumPurple, 7, 2, true); Marker(result.TargetPoint, Brushes.SeaGreen, 10, 3);
        if (model.CurrentPlacement != null) { Marker(model.CurrentPlacement.TargetPoint, orange, 13, 4, true); Marker(model.CurrentPlacement.ResultPoint, Brushes.IndianRed, 16, 5); }
        DrawText(dc, "1 入力   2 対象（補正前）   3 取得点 / 配置先", new(16, ActualHeight - 73), ink, 11);
        if (placement != null) DrawText(dc, "4 配置の位置合わせ   5 出力    ▭ 青: 基準 / 橙: 配置", new(16, ActualHeight - 55), ink, 11);
        var axis = new Point(ActualWidth - 80, 55); var axisPen = new Pen(ink, 1);
        dc.DrawLine(axisPen, axis, new(axis.X + 30, axis.Y)); dc.DrawLine(axisPen, new(axis.X + 30, axis.Y), new(axis.X + 24, axis.Y - 4));
        dc.DrawLine(axisPen, axis, new(axis.X, axis.Y + sy * 28)); dc.DrawLine(axisPen, new(axis.X, axis.Y + sy * 28), new(axis.X - 4, axis.Y + sy * 22));
        DrawText(dc, "+X", new(axis.X + 31, axis.Y - 8), ink, 10); DrawText(dc, "+Y", new(axis.X - 8, axis.Y + sy * 30 - 5), ink, 10);
        if (reference.Width * scale < 0.5 || reference.Height * scale < 0.5 || (placement is Rect pr && (pr.Width * scale < 0.5 || pr.Height * scale < 0.5)))
            DrawText(dc, "サイズ差が大きいため、一部はサブピクセル表示です。", new(16, 34), ink, 11);
    }
    private void DrawText(DrawingContext dc, string text, Point point, Brush brush, double size) => dc.DrawText(new FormattedText(text, CultureInfo.GetCultureInfo("ja-JP"), FlowDirection.LeftToRight, new Typeface("Yu Gothic UI"), size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip), point);
}
