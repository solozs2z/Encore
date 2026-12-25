using System.Windows;
using System.Windows.Media;

namespace Encore.Controls;

public sealed class SnowCap : FrameworkElement
{
    public static readonly DependencyProperty DepthProperty = DependencyProperty.Register(
        nameof(Depth), typeof(double), typeof(SnowCap), new FrameworkPropertyMetadata(1d, FrameworkPropertyMetadataOptions.AffectsRender));

    private static readonly Brush Snow = Freeze(new LinearGradientBrush(Color.FromRgb(255, 255, 255), Color.FromRgb(196, 224, 246), 90));

    public SnowCap()
    {
        IsHitTestVisible = false;
        SizeChanged += (_, _) => InvalidateVisual();
    }

    public double Depth
    {
        get => (double)GetValue(DepthProperty);
        set => SetValue(DepthProperty, value);
    }

    public double Inset { get; set; } = 8;

    protected override void OnRender(DrawingContext context)
    {
        var width = ActualWidth;
        var ground = ActualHeight * 0.62;
        if (width < 40 || Depth <= 0.02)
            return;
        var random = new Random((int)width);
        var left = Inset;
        var right = width - Inset;
        var peak = ground * Depth;
        var drip = (ActualHeight - ground) * Depth;

        var tops = new List<Point> { new(left, ground) };
        for (var x = left + 6; x < right - 10; x += 20 + random.NextDouble() * 34)
        {
            var edge = Math.Min(1, Math.Min(x - left, right - x) / 42);
            tops.Add(new Point(x, ground - peak * edge * (0.55 + random.NextDouble() * 0.45)));
        }
        tops.Add(new Point(right, ground));

        var bottoms = new List<Point> { new(right, ground) };
        for (var x = right - 12; x > left + 10; x -= 14 + random.NextDouble() * 38)
            bottoms.Add(new Point(x, ground + drip * Math.Pow(random.NextDouble(), 1.6)));
        bottoms.Add(new Point(left, ground));

        var geometry = new StreamGeometry();
        using (var figure = geometry.Open())
        {
            figure.BeginFigure(tops[0], true, true);
            Curve(figure, tops);
            Curve(figure, bottoms);
        }
        geometry.Freeze();
        context.DrawGeometry(Snow, null, geometry);
    }

    private static void Curve(StreamGeometryContext figure, List<Point> points)
    {
        for (var i = 1; i < points.Count; i++)
        {
            var from = points[i - 1];
            var to = points[i];
            var middle = (from.X + to.X) / 2;
            figure.BezierTo(new Point(middle, from.Y), new Point(middle, to.Y), to, true, true);
        }
    }

    private static Brush Freeze(Brush brush)
    {
        brush.Freeze();
        return brush;
    }
}
