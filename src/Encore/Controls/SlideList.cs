using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Encore.Theming;

namespace Encore.Controls;

[TemplatePart(Name = "PART_Indicator", Type = typeof(FrameworkElement))]
[TemplatePart(Name = "PART_Items", Type = typeof(FrameworkElement))]
public sealed class SlideList : ListBox
{
    private readonly TranslateTransform _shift = new();
    private FrameworkElement? _indicator;
    private FrameworkElement? _items;
    private Rect _target;

    public SlideList()
    {
        SelectionChanged += (_, _) => QueuePlace(true);
        SizeChanged += (_, _) => QueuePlace(false);
        IsVisibleChanged += (_, _) => QueuePlace(false);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _indicator = (FrameworkElement)GetTemplateChild("PART_Indicator");
        _items = (FrameworkElement)GetTemplateChild("PART_Items");
        _indicator.RenderTransform = _shift;
        _indicator.Opacity = 0;
        QueuePlace(false);
    }

    private void QueuePlace(bool animate) => Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => Place(animate));

    private void Place(bool animate)
    {
        if (_indicator is null || _items is null || !IsVisible)
            return;
        if (SelectedItem is null || ItemContainerGenerator.ContainerFromItem(SelectedItem) is not ListBoxItem { ActualWidth: > 0 } item)
        {
            _target = default;
            Motion.To(_indicator, OpacityProperty, 0, 120);
            return;
        }
        var target = item.TransformToAncestor(_items).TransformBounds(new Rect(item.RenderSize));
        if (target == _target)
            return;
        var first = _target.Width == 0;
        _target = target;
        var time = animate && !first ? 280 : 1;
        Motion.To(_shift, TranslateTransform.XProperty, target.X, time);
        Motion.To(_shift, TranslateTransform.YProperty, target.Y, time);
        if (first)
        {
            Motion.Set(_indicator, WidthProperty, target.Width);
            Motion.Set(_indicator, HeightProperty, target.Height);
        }
        Motion.To(_indicator, WidthProperty, target.Width, time);
        Motion.To(_indicator, HeightProperty, target.Height, time);
        Motion.To(_indicator, OpacityProperty, 1, 120);
    }
}
