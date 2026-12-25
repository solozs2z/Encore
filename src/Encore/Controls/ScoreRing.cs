using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Encore.Theming;

namespace Encore.Controls;

public sealed class ScoreRing : FrameworkElement
{
    private const int Ticks = 72;
    private const double Sweep = 280;
    private const double Length = 15;

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(double), typeof(ScoreRing), new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty RunProperty = DependencyProperty.Register(
        nameof(Run), typeof(double), typeof(ScoreRing), new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty LitProperty = LoadBar.FillProperty.AddOwner(typeof(ScoreRing), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty DimProperty = LoadBar.TrackProperty.AddOwner(typeof(ScoreRing), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    private bool _working;

    public ScoreRing()
    {
        SetResourceReference(LitProperty, "Brush.Accent");
        SetResourceReference(DimProperty, "Brush.Track");
        IsVisibleChanged += (_, _) => Turn();
    }

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public double Run
    {
        get => (double)GetValue(RunProperty);
        set => SetValue(RunProperty, value);
    }

    public bool Working
    {
        get => _working;
        set
        {
            _working = value;
            Turn();
        }
    }

    private void Turn() => BeginAnimation(RunProperty, _working && IsVisible && !Motion.Reduced
        ? new DoubleAnimation(0, 1, TimeSpan.FromSeconds(1.5)) { RepeatBehavior = RepeatBehavior.Forever }
        : null);

    protected override void OnRender(DrawingContext context)
    {
        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        var radius = Math.Min(ActualWidth, ActualHeight) / 2 - 3;
        if (radius < Length * 2)
            return;
        var lit = Line((Brush?)GetValue(LitProperty));
        var dim = Line((Brush?)GetValue(DimProperty));
        var front = Value * Ticks;
        for (var i = 0; i < Ticks; i++)
        {
            var share = Math.Clamp(front - i, 0, 1);
            var angle = (-90 - Sweep / 2 + Sweep * i / (Ticks - 1)) * Math.PI / 180;
            var direction = new Vector(Math.Cos(angle), Math.Sin(angle));
            var grown = share > 0 && share < 1 || i == (int)front - 1 && front >= 1 ? 3 : 0;
            var (outer, inner) = (center + direction * (radius + Math.Min(grown, 2)), center + direction * (radius - Length - grown));
            context.DrawLine(dim, inner, outer);
            var glow = 0d;
            if (_working)
            {
                var behind = (Run * (Ticks + 16) - i) / 14;
                glow = behind is >= 0 and <= 1 ? 1 - behind : 0;
            }
            var strength = _working ? Math.Max(share * 0.35, glow) : share;
            if (strength <= 0)
                continue;
            context.PushOpacity(strength);
            context.DrawLine(lit, inner, outer);
            context.Pop();
        }
    }

    private static Pen Line(Brush? brush)
    {
        var pen = new Pen(brush, 3.4) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        if (pen.CanFreeze)
            pen.Freeze();
        return pen;
    }
}
