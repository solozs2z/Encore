using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;

namespace Encore.Controls;

public sealed class ValueSlider : StackPanel
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(double), typeof(ValueSlider),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, (element, _) => ((ValueSlider)element).Show()));

    private readonly Slider _slider = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _text = new() { Width = 64, FontSize = 13.5, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
    private string _format = "0";

    public ValueSlider()
    {
        Orientation = Orientation.Horizontal;
        Typography.SetNumeralAlignment(_text, FontNumeralAlignment.Tabular);
        _text.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Muted");
        Children.Add(_slider);
        Children.Add(_text);
        _slider.IsSnapToTickEnabled = true;
        _slider.SetBinding(System.Windows.Controls.Primitives.RangeBase.ValueProperty, new Binding(nameof(Value)) { Source = this, Mode = BindingMode.TwoWay });
        Show();
    }

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public double From
    {
        get => _slider.Minimum;
        set => _slider.Minimum = value;
    }

    public double To
    {
        get => _slider.Maximum;
        set => _slider.Maximum = value;
    }

    public double Step
    {
        get => _slider.TickFrequency;
        set
        {
            _slider.TickFrequency = value;
            _slider.SmallChange = value;
            _slider.LargeChange = value * 5;
        }
    }

    public double Length
    {
        get => _slider.Width;
        set => _slider.Width = value;
    }

    public string Format
    {
        get => _format;
        set
        {
            _format = value;
            Show();
        }
    }

    private void Show() => _text.Text = Value.ToString(_format, CultureInfo.CurrentCulture);
}
