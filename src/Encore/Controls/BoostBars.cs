using System.Windows;
using System.Windows.Media;

namespace Encore.Controls;

public sealed class BoostBars : FrameworkElement
{
    private const int Bars = 3;
    private const double Thick = 3;
    private const double Gap = 2;

    public static readonly DependencyProperty LevelProperty = DependencyProperty.Register(
        nameof(Level), typeof(int), typeof(BoostBars), new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FillProperty = LoadBar.FillProperty.AddOwner(typeof(BoostBars), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty TrackProperty = LoadBar.TrackProperty.AddOwner(typeof(BoostBars), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public BoostBars()
    {
        Width = Bars * Thick + (Bars - 1) * Gap;
        Height = 11;
        SetResourceReference(FillProperty, "Brush.Accent");
        SetResourceReference(TrackProperty, "Brush.Track");
    }

    public int Level
    {
        get => (int)GetValue(LevelProperty);
        set => SetValue(LevelProperty, value);
    }

    protected override void OnRender(DrawingContext context)
    {
        for (var i = 0; i < Bars; i++)
        {
            var height = ActualHeight * (i + 1.5) / (Bars + 0.5);
            context.DrawRoundedRectangle((Brush?)GetValue(i < Level ? FillProperty : TrackProperty), null, new Rect(i * (Thick + Gap), ActualHeight - height, Thick, height), 1, 1);
        }
    }
}
