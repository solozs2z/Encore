using System.Windows;
using System.Windows.Media;

namespace Encore.Controls;

public sealed class Logo : FrameworkElement
{
    public static readonly DependencyProperty BarsProperty = DependencyProperty.Register(
        nameof(Bars), typeof(Brush), typeof(Logo), new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty DotsProperty = DependencyProperty.Register(
        nameof(Dots), typeof(Brush), typeof(Logo), new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));

    public Brush Bars
    {
        get => (Brush)GetValue(BarsProperty);
        set => SetValue(BarsProperty, value);
    }

    public Brush Dots
    {
        get => (Brush)GetValue(DotsProperty);
        set => SetValue(DotsProperty, value);
    }

    protected override Size MeasureOverride(Size available) => new(Width, Height);

    protected override void OnRender(DrawingContext context)
    {
        var unit = ActualHeight / 18;
        var round = 2.35 * unit;
        context.DrawRoundedRectangle(Bars, null, new Rect(0, 0, 16 * unit, 4.7 * unit), round, round);
        context.DrawRoundedRectangle(Bars, null, new Rect(0, 6.65 * unit, 9.6 * unit, 4.7 * unit), round, round);
        context.DrawRoundedRectangle(Bars, null, new Rect(0, 13.3 * unit, 16 * unit, 4.7 * unit), round, round);
        context.DrawEllipse(Dots, null, new Point(13.65 * unit, 9 * unit), round, round);
    }
}
