using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;

namespace CoordinateAssistant.Core;

public enum AnchorPosition { TopLeft, TopCenter, TopRight, MiddleLeft, Center, MiddleRight, BottomLeft, BottomCenter, BottomRight }
public enum CoordinateSystem { Screen, Cartesian }
public enum CalculationMode { Point, Placement }
public readonly record struct Point2D(decimal X, decimal Y);
public readonly record struct NormalizedAnchor(decimal U, decimal V)
{
    public static NormalizedAnchor From(AnchorPosition anchor)
    {
        if (!Enum.IsDefined(anchor)) throw new ArgumentOutOfRangeException(nameof(anchor));
        return new((int)anchor % 3 / 2m, (int)anchor / 3 / 2m);
    }
}
public readonly record struct Size2D
{
    public decimal Width { get; }
    public decimal Height { get; }
    public Size2D(decimal width, decimal height)
    {
        if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width), "幅と高さは0より大きい値が必要です。");
        Width = width; Height = height;
    }
    public bool IsValid => Width > 0 && Height > 0;
}
public sealed record Rectangle2D
{
    public Point2D Position { get; }
    public Size2D Size { get; }
    public Rectangle2D(Point2D position, Size2D size)
    {
        if (!size.IsValid) throw new ArgumentException("無効なサイズです。", nameof(size));
        Position = position; Size = size;
    }
}
public sealed record PointCalculationRequest(Rectangle2D Reference, AnchorPosition InputAnchor, AnchorPosition TargetAnchor, CoordinateSystem CoordinateSystem, Point2D Offset);
public sealed record PlacementCalculationRequest(PointCalculationRequest PointRequest, Size2D PlacementSize, AnchorPosition AlignmentAnchor, AnchorPosition OutputAnchor);
public sealed record PointCalculationResult(Point2D TargetPoint, Point2D ReferenceTopLeft, Point2D AnchorPoint);
public sealed record PlacementCalculationResult(Point2D TargetPoint, Point2D ResultPoint, Point2D ReferenceTopLeft, Point2D PlacementTopLeft, Point2D AnchorPoint);
public sealed record ValidationResult(bool IsValid, string Message);

public static class Calculator
{
    public static int YSign(CoordinateSystem system) => system switch { CoordinateSystem.Screen => 1, CoordinateSystem.Cartesian => -1, _ => throw new ArgumentOutOfRangeException(nameof(system)) };
    public static PointCalculationResult Calculate(PointCalculationRequest r)
    {
        var a = NormalizedAnchor.From(r.InputAnchor); var b = NormalizedAnchor.From(r.TargetAnchor);
        var s = YSign(r.CoordinateSystem); var p = r.Reference.Position; var z = r.Reference.Size;
        var anchor = new Point2D(p.X + z.Width * (b.U - a.U), p.Y + s * z.Height * (b.V - a.V));
        return new(new(anchor.X + r.Offset.X, anchor.Y + r.Offset.Y), new(p.X - z.Width * a.U, p.Y - s * z.Height * a.V), anchor);
    }
    public static PlacementCalculationResult Calculate(PlacementCalculationRequest r)
    {
        if (!r.PlacementSize.IsValid) throw new ArgumentException("配置サイズが無効です。");
        var p = Calculate(r.PointRequest); var c = NormalizedAnchor.From(r.AlignmentAnchor); var d = NormalizedAnchor.From(r.OutputAnchor);
        var s = YSign(r.PointRequest.CoordinateSystem); var z = r.PlacementSize;
        return new(p.TargetPoint, new(p.TargetPoint.X + z.Width * (d.U - c.U), p.TargetPoint.Y + s * z.Height * (d.V - c.V)), p.ReferenceTopLeft,
            new(p.TargetPoint.X - z.Width * c.U, p.TargetPoint.Y - s * z.Height * c.V), p.AnchorPoint);
    }
}

public static partial class Numeric
{
    [GeneratedRegex(@"^[+-]?(?:[0-9]+(?:\.[0-9]*)?|\.[0-9]+)$")]
    private static partial Regex Syntax();
    public static ValidationResult Parse(string? text, out decimal value, bool positive = false)
    {
        value = 0; var t = text?.Trim() ?? "";
        if (!Syntax().IsMatch(t)) return new(false, "半角数字と小数点で数値を入力してください。");
        if (!decimal.TryParse(t, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value)) return new(false, "decimalの範囲を超えています。");
        // Compare integer coefficients at a common scale to detect TryParse rounding.
        var unsigned = t.TrimStart('+', '-'); var dot = unsigned.IndexOf('.');
        var scale = dot < 0 ? 0 : unsigned.Length - dot - 1;
        var coefficient = BigInteger.Parse(unsigned.Replace(".", ""), CultureInfo.InvariantCulture);
        var bits = decimal.GetBits(decimal.Abs(value));
        var actual = (BigInteger)(uint)bits[0] + ((BigInteger)(uint)bits[1] << 32) + ((BigInteger)(uint)bits[2] << 64);
        var actualScale = (bits[3] >> 16) & 255;
        if (coefficient * BigInteger.Pow(10, actualScale) != actual * BigInteger.Pow(10, scale)) return new(false, "decimalで正確に表せる精度を超えています。");
        if (positive && value <= 0) return new(false, "幅と高さは0より大きい値を入力してください。");
        return new(true, "");
    }
    public static string Format(decimal value) => value == 0 ? "0" : value.ToString("0.############################", CultureInfo.InvariantCulture);
}
