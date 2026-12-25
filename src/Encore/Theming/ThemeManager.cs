using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Encore.Core;

namespace Encore.Theming;

public sealed class ThemeManager
{
    private const int Steps = 12;

    private readonly LookOptions _look;
    private readonly DispatcherTimer _blend = new(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(20) };
    private ResourceDictionary _live;
    private FrameworkElement? _root;
    private Dictionary<string, Color> _shown;
    private Dictionary<string, Color> _from = [];
    private Dictionary<string, Color> _to = [];
    private int _step;

    public ThemeManager(LookOptions look)
    {
        _look = look;
        Current = Theme.Find(look.Theme);
        _shown = Palette().ToDictionary(entry => entry.Key, entry => entry.Color);
        _live = Paint(_shown);
        _blend.Tick += (_, _) => Advance();
        look.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName is nameof(LookOptions.Theme) or nameof(LookOptions.Accent))
                Apply();
        };
    }

    public event Action? Changed;

    public Theme Current { get; private set; }

    public Color Accent => _look.Accent.Length > 0 ? (Color)ColorConverter.ConvertFromString(_look.Accent) : Current.Accent;

    public void Attach(FrameworkElement root)
    {
        _root = root;
        root.Resources.MergedDictionaries.Add(_live);
    }

    private void Apply()
    {
        Current = Theme.Find(_look.Theme);
        _from = _shown;
        _to = Palette().ToDictionary(entry => entry.Key, entry => entry.Color);
        _step = Motion.Reduced ? Steps - 1 : 0;
        Advance();
        if (_step < Steps)
            _blend.Start();
        Changed?.Invoke();
    }

    private void Advance()
    {
        _step++;
        var amount = 1 - Math.Pow(1 - (double)_step / Steps, 3);
        _shown = _to.ToDictionary(entry => entry.Key, entry => Blend(_from[entry.Key], entry.Value, amount));
        var next = Paint(_shown);
        if (_root is not null)
        {
            var dictionaries = _root.Resources.MergedDictionaries;
            dictionaries[dictionaries.IndexOf(_live)] = next;
        }
        _live = next;
        if (_step >= Steps)
            _blend.Stop();
    }

    private static ResourceDictionary Paint(Dictionary<string, Color> colors)
    {
        var dictionary = new ResourceDictionary();
        foreach (var (key, color) in colors)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            dictionary[key] = brush;
        }
        return dictionary;
    }

    private IEnumerable<(string Key, Color Color)> Palette()
    {
        var accent = Accent;
        yield return ("Brush.Base", Current.Base);
        yield return ("Brush.Raised", Current.Raised);
        yield return ("Brush.Line", Current.Line);
        yield return ("Brush.Text", Current.Text);
        yield return ("Brush.Muted", Current.Muted);
        yield return ("Brush.Faint", Current.Faint);
        yield return ("Brush.Accent", accent);
        yield return ("Brush.Good", Hsl.Luminance(Current.Base) > 0.3 ? Color.FromRgb(0x1F, 0x7A, 0x45) : Color.FromRgb(0x7F, 0xD6, 0x9B));
        yield return ("Brush.Bad", Hsl.Luminance(Current.Base) > 0.3 ? Color.FromRgb(0xA8, 0x4A, 0x08) : Color.FromRgb(0xFF, 0xA5, 0x66));
        yield return ("Brush.OnAccent", Hsl.Luminance(accent) > 0.3 ? Blend(Colors.Black, accent, 0.14) : Colors.White);
        yield return ("Brush.Track", Color.FromArgb(46, Current.Text.R, Current.Text.G, Current.Text.B));
    }

    private static Color Blend(Color from, Color to, double amount) => Color.FromArgb(
        (byte)Math.Round(from.A + (to.A - from.A) * amount),
        (byte)Math.Round(from.R + (to.R - from.R) * amount),
        (byte)Math.Round(from.G + (to.G - from.G) * amount),
        (byte)Math.Round(from.B + (to.B - from.B) * amount));
}
