using System.Windows;
using System.Windows.Media;

namespace Encore.Controls;

public sealed class LoadBar : FrameworkElement
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(double), typeof(LoadBar), new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill), typeof(Brush), typeof(LoadBar), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty TrackProperty = DependencyProperty.Register(
        nameof(Track), typeof(Brush), typeof(LoadBar), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public LoadBar()
    {
        Height = 4;
        SetResourceReference(FillProperty, "Brush.Accent");
        SetResourceReference(TrackProperty, "Brush.Track");
    }

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public Brush? Fill
    {
        get => (Brush?)GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    public Brush? Track
    {
        get => (Brush?)GetValue(TrackProperty);
        set => SetValue(TrackProperty, value);
    }

    protected override void OnRender(DrawingContext context)
    {
        var round = ActualHeight / 2;
        context.DrawRoundedRectangle(Track, null, new Rect(0, 0, ActualWidth, ActualHeight), round, round);
        var width = ActualWidth * Math.Clamp(Value, 0, 1);
        if (width >= 1)
            context.DrawRoundedRectangle(Fill, null, new Rect(0, 0, Math.Max(width, ActualHeight), ActualHeight), round, round);
    }
}
