using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Encore.Theming;

namespace Encore.Controls;

public sealed class RollingNumber : StackPanel
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(double), typeof(RollingNumber), new PropertyMetadata(0d, (element, _) => ((RollingNumber)element).Show()));

    public static readonly DependencyProperty FormatProperty = DependencyProperty.Register(
        nameof(Format), typeof(string), typeof(RollingNumber), new PropertyMetadata("N0", (element, _) => ((RollingNumber)element).Show()));

    private readonly List<Cell> _cells = [];

    public RollingNumber()
    {
        Orientation = Orientation.Horizontal;
        Typography.SetNumeralAlignment(this, FontNumeralAlignment.Tabular);
        Loaded += (_, _) => Show();
    }

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public string Format
    {
        get => (string)GetValue(FormatProperty);
        set => SetValue(FormatProperty, value);
    }

    private void Show()
    {
        if (!IsLoaded)
            return;
        var text = Value.ToString(Format, CultureInfo.CurrentCulture);
        while (_cells.Count > text.Length)
        {
            _cells.RemoveAt(0);
            Children.RemoveAt(0);
        }
        while (_cells.Count < text.Length)
        {
            var cell = new Cell();
            _cells.Insert(0, cell);
            Children.Insert(0, cell);
        }
        for (var i = 0; i < text.Length; i++)
            _cells[i].Show(text[i], (text.Length - 1 - i) * 24);
    }

    private sealed class Cell : Grid
    {
        private readonly TranslateTransform _shift = new();
        private StackPanel? _digits;
        private TextBlock? _symbol;
        private double _height;
        private char _current;

        public Cell()
        {
            ClipToBounds = true;
        }

        public void Show(char value, double delay)
        {
            if (value == _current)
                return;
            _current = value;
            if (!char.IsAsciiDigit(value))
            {
                Children.Clear();
                _digits = null;
                Height = double.NaN;
                Children.Add(_symbol = new TextBlock { Text = value.ToString() });
                return;
            }

            var fresh = _digits is null;
            if (_digits is null)
            {
                Children.Clear();
                _symbol = null;
                _digits = new StackPanel { RenderTransform = _shift, VerticalAlignment = VerticalAlignment.Top };
                for (var digit = 0; digit < 10; digit++)
                    _digits.Children.Add(new TextBlock { Text = digit.ToString(CultureInfo.InvariantCulture), HorizontalAlignment = HorizontalAlignment.Center });
                var canvas = new Canvas();
                canvas.Children.Add(_digits);
                Children.Add(canvas);
                _digits.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                _height = _digits.DesiredSize.Height / 10;
                Height = _height;
                Width = _digits.DesiredSize.Width;
            }
            var offset = -(value - '0') * _height;
            if (fresh)
                Motion.Set(_shift, TranslateTransform.YProperty, offset);
            else
                Motion.To(_shift, TranslateTransform.YProperty, offset, 520, Motion.Out, delay);
        }
    }
}
