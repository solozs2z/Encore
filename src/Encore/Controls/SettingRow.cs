using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Encore.Controls;

public sealed class SettingRow : HeaderedContentControl
{
    public static readonly DependencyProperty HintProperty = DependencyProperty.Register(
        nameof(Hint), typeof(string), typeof(SettingRow), new PropertyMetadata(""));

    private bool _pressed;

    public string Hint
    {
        get => (string)GetValue(HintProperty);
        set => SetValue(HintProperty, value);
    }

    private ToggleButton? Switch => Content as ToggleButton ?? (Content as Panel)?.Children.OfType<ToggleButton>().FirstOrDefault();

    protected override void OnMouseEnter(MouseEventArgs args)
    {
        base.OnMouseEnter(args);
        Cursor = Switch is { IsEnabled: true } ? Cursors.Hand : null;
    }

    protected override void OnMouseLeave(MouseEventArgs args)
    {
        base.OnMouseLeave(args);
        _pressed = false;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs args)
    {
        base.OnMouseLeftButtonDown(args);
        _pressed = true;
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs args)
    {
        base.OnMouseLeftButtonUp(args);
        if (!_pressed || Switch is not { IsEnabled: true, IsVisible: true } toggle)
            return;
        _pressed = false;
        toggle.SetCurrentValue(ToggleButton.IsCheckedProperty, toggle.IsChecked != true);
        toggle.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, toggle));
    }
}
