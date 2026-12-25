using System.Windows;
using System.Windows.Media;

namespace Encore.Controls;

public sealed class Sparkline : FrameworkElement
{
    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
        nameof(Stroke), typeof(Brush), typeof(Sparkline), new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));

    private IReadOnlyList<double> _values = [];

    public Brush Stroke
    {
        get => (Brush)GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    public double Thickness { get; set; } = 1.6;
    public bool Filled { get; set; }
    public bool FromZero { get; set; }
    public double Top { get; set; }

    public IReadOnlyList<double> Values
    {
        get => _values;
        set
        {
            _values = value;
            InvalidateVisual();
        }
    }

    protected override void OnRender(DrawingContext context)
    {
        if (_values.Count < 2 || ActualWidth < 4)
            return;
        var low = FromZero ? 0 : _values.Min();
        var high = Math.Max(Top, _values.Max());
        var range = Math.Max(high - low, 1);
        var usable = ActualHeight - Thickness * 2;
        Point At(int index) => new(
            index * ActualWidth / (_values.Count - 1),
            Thickness + usable * (1 - (_values[index] - low) / range));

        var line = new StreamGeometry();
        using (var figure = line.Open())
        {
            figure.BeginFigure(At(0), false, false);
            for (var i = 1; i < _values.Count; i++)
                figure.LineTo(At(i), true, true);
        }
        line.Freeze();

        if (Filled)
        {
            var area = new StreamGeometry();
            using (var figure = area.Open())
            {
                figure.BeginFigure(new Point(0, ActualHeight), true, true);
                for (var i = 0; i < _values.Count; i++)
                    figure.LineTo(At(i), false, false);
                figure.LineTo(new Point(ActualWidth, ActualHeight), false, false);
            }
            area.Freeze();
            context.PushOpacity(0.13);
            context.DrawGeometry(Stroke, null, area);
            context.Pop();
        }

        var pen = new Pen(Stroke, Thickness) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        context.DrawGeometry(null, pen, line);
        if (Filled)
            context.DrawEllipse(Stroke, null, At(_values.Count - 1), Thickness * 1.9, Thickness * 1.9);
    }
}
