using System.Windows;
using System.Windows.Media;
using Encore.Theming;

namespace Encore.Controls;

public sealed class AmbienceLayer : FrameworkElement
{
    private const int Most = 150;

    private readonly List<Particle> _particles = [];
    private readonly Random _random = new();
    private Ambience _kind;
    private double _amount;
    private bool _running;
    private TimeSpan _last;
    private double _time;

    public AmbienceLayer()
    {
        IsHitTestVisible = false;
        Unloaded += (_, _) => Stop();
        SizeChanged += (_, args) =>
        {
            if (args.PreviousSize.Height > 0)
                return;
            _particles.Clear();
            Fill(true);
        };
    }

    public void Configure(Ambience kind, double amount)
    {
        if (kind != _kind)
            _particles.Clear();
        _kind = kind;
        _amount = amount;
        if (_running)
            Fill(true);
        InvalidateVisual();
    }

    public void Start()
    {
        if (_running || Motion.Reduced)
            return;
        _running = true;
        _last = TimeSpan.Zero;
        if (ActualHeight > 0)
            Fill(true);
        CompositionTarget.Rendering += OnRendering;
    }

    public void Pause()
    {
        if (!_running)
            return;
        _running = false;
        CompositionTarget.Rendering -= OnRendering;
    }

    public void Stop()
    {
        if (!_running)
            return;
        _running = false;
        CompositionTarget.Rendering -= OnRendering;
        _particles.Clear();
        InvalidateVisual();
    }

    private void Fill(bool anywhere)
    {
        if (Motion.Reduced)
            return;
        var density = _kind switch
        {
            Ambience.Snow => 1,
            Ambience.Embers => 0.45,
            Ambience.Bubbles => 0.28,
            Ambience.Petals => 0.3,
            _ => 0
        };
        var wanted = (int)(Most * density * _amount);
        while (_particles.Count > wanted)
            _particles.RemoveAt(_particles.Count - 1);
        while (_particles.Count < wanted)
            _particles.Add(Spawn(new Particle(), anywhere));
    }

    private Particle Spawn(Particle particle, bool anywhere)
    {
        var rising = _kind is Ambience.Embers or Ambience.Bubbles;
        var depth = Math.Pow(_random.NextDouble(), 1.7);
        particle.X = _random.NextDouble() * (ActualWidth + 200) - 100;
        particle.Y = anywhere ? _random.NextDouble() * ActualHeight : rising ? ActualHeight + 20 : -20;
        particle.Phase = _random.NextDouble() * Math.Tau;
        particle.Life = 0.6 + _random.NextDouble() * 0.4;
        (particle.Size, particle.Speed, particle.Sway) = _kind switch
        {
            Ambience.Snow => (1.2 + depth * 4.2, 34 + depth * 92, 10 + depth * 22),
            Ambience.Embers => (0.9 + depth * 1.9, 40 + depth * 120, 26),
            Ambience.Bubbles => (3 + depth * 13, 26 + depth * 46, 16),
            _ => (5 + depth * 6, 36 + depth * 44, 46)
        };
        return particle;
    }

    private void OnRendering(object? sender, EventArgs args)
    {
        var now = ((RenderingEventArgs)args).RenderingTime;
        if (now == _last)
            return;
        var elapsed = _last == TimeSpan.Zero ? 0 : Math.Min(0.1, (now - _last).TotalSeconds);
        if (_last != TimeSpan.Zero && (now - _last).TotalMilliseconds < Services.Footprint.DrawInterval)
            return;
        _last = now;
        _time += elapsed;
        var rising = _kind is Ambience.Embers or Ambience.Bubbles;
        foreach (var particle in _particles)
        {
            particle.Y += (rising ? -1 : 1) * particle.Speed * elapsed;
            particle.X += Math.Sin(_time * 0.9 + particle.Phase) * particle.Sway * elapsed + (_kind == Ambience.Snow ? 9 * elapsed : 0);
            if (particle.Y > ActualHeight + 24 || particle.Y < -24)
                Spawn(particle, false);
        }
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext context)
    {
        foreach (var particle in _particles)
        {
            var center = new Point(particle.X, particle.Y);
            switch (_kind)
            {
                case Ambience.Snow:
                    context.DrawEllipse(Palette.Snow[Math.Min(3, (int)(particle.Size / 1.5))], null, center, particle.Size, particle.Size);
                    break;
                case Ambience.Embers:
                    var glow = 0.5 + 0.5 * Math.Sin(_time * 5 + particle.Phase * 3);
                    context.DrawEllipse(Palette.EmberGlow, null, center, particle.Size * 3.4, particle.Size * 3.4);
                    context.DrawEllipse(glow > 0.4 ? Palette.EmberHot : Palette.EmberCool, null, center, particle.Size, particle.Size);
                    break;
                case Ambience.Bubbles:
                    context.DrawEllipse(Palette.BubbleFill, Palette.BubbleRim, center, particle.Size, particle.Size);
                    context.DrawEllipse(Palette.BubbleShine, null, new Point(center.X - particle.Size * 0.35, center.Y - particle.Size * 0.4), particle.Size * 0.18, particle.Size * 0.18);
                    break;
                case Ambience.Petals:
                    var turn = (_time * 40 + particle.Phase * 57) % 360;
                    context.PushTransform(new TranslateTransform(center.X, center.Y));
                    context.PushTransform(new RotateTransform(turn));
                    context.PushTransform(new ScaleTransform(particle.Size / 10, particle.Size / 10 * (0.45 + 0.55 * Math.Abs(Math.Sin(_time * 1.3 + particle.Phase)))));
                    context.DrawGeometry(particle.Life > 0.8 ? Palette.PetalLight : Palette.PetalDeep, null, Palette.Petal);
                    context.Pop();
                    context.Pop();
                    context.Pop();
                    break;
            }
        }
    }

    private sealed class Particle
    {
        public double X;
        public double Y;
        public double Size;
        public double Speed;
        public double Sway;
        public double Phase;
        public double Life;
    }

    private static class Palette
    {
        public static readonly Brush[] Snow = [Solid(110, 255, 255, 255), Solid(160, 255, 255, 255), Solid(205, 255, 255, 255), Solid(235, 255, 255, 255)];
        public static readonly Brush EmberHot = Solid(255, 255, 205, 110);
        public static readonly Brush EmberCool = Solid(220, 240, 110, 50);
        public static readonly Brush EmberGlow = Solid(34, 255, 120, 40);
        public static readonly Brush BubbleFill = Solid(24, 120, 255, 230);
        public static readonly Brush BubbleShine = Solid(170, 235, 255, 250);
        public static readonly Pen BubbleRim = Line(Solid(105, 150, 255, 236), 1.1);
        public static readonly Brush PetalLight = Solid(225, 255, 196, 214);
        public static readonly Brush PetalDeep = Solid(215, 255, 150, 184);
        public static readonly Geometry Petal = Shape("M0,-10 C8,-8 9,4 0,10 C-9,4 -8,-8 0,-10 Z");

        private static SolidColorBrush Solid(byte a, byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
            brush.Freeze();
            return brush;
        }

        private static Pen Line(Brush brush, double thickness)
        {
            var pen = new Pen(brush, thickness);
            pen.Freeze();
            return pen;
        }

        private static Geometry Shape(string path)
        {
            var geometry = Geometry.Parse(path);
            geometry.Freeze();
            return geometry;
        }
    }
}
