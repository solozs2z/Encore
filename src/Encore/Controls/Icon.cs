using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace Encore.Controls;

public sealed class Icon : FrameworkElement
{
    private const double Box = 256;

    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
        nameof(Kind), typeof(string), typeof(Icon), new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
        typeof(Icon), new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    public string Kind
    {
        get => (string)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    public Brush Foreground
    {
        get => (Brush)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    protected override Size MeasureOverride(Size available) => new(
        double.IsNaN(Width) ? 18 : Width,
        double.IsNaN(Height) ? double.IsNaN(Width) ? 18 : Width : Height);

    protected override void OnRender(DrawingContext context)
    {
        if (Kind.Length == 0 || Application.Current.TryFindResource("Icon." + Kind) is not Geometry geometry)
            return;
        var size = Math.Min(ActualWidth, ActualHeight);
        var scale = size / Box;
        context.PushTransform(new TranslateTransform((ActualWidth - size) / 2, (ActualHeight - size) / 2));
        context.PushTransform(new ScaleTransform(scale, scale));
        context.DrawGeometry(Foreground, null, geometry);
        context.Pop();
        context.Pop();
    }
}
