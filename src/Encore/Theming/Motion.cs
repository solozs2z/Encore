using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Encore.Theming;

public static class Motion
{
    private const int MostInTurn = 16;

    public static readonly IEasingFunction Out = Frozen(new QuinticEase { EasingMode = EasingMode.EaseOut });
    public static readonly IEasingFunction In = Frozen(new CubicEase { EasingMode = EasingMode.EaseIn });
    public static readonly IEasingFunction Settle = Frozen(new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.22 });

    public static bool Reduced { get; set; }

    public static void To(IAnimatable target, DependencyProperty property, double value, double milliseconds, IEasingFunction? ease = null, double delay = 0, Action? done = null)
    {
        if (Reduced)
            (milliseconds, delay) = (1, 0);
        if (target is DependencyObject element && element.GetValue(property) is double.NaN)
            element.SetValue(property, 0d);
        var animation = new DoubleAnimation(value, TimeSpan.FromMilliseconds(milliseconds))
        {
            EasingFunction = ease ?? Out,
            BeginTime = TimeSpan.FromMilliseconds(delay)
        };
        if (done is not null)
            animation.Completed += (_, _) => done();
        target.BeginAnimation(property, animation);
    }

    public static void Set(DependencyObject target, DependencyProperty property, double value)
    {
        ((IAnimatable)target).BeginAnimation(property, null);
        target.SetValue(property, value);
    }

    public static void Enter(FrameworkElement element, double fromX, double fromY, double milliseconds = 260, double delay = 0)
    {
        if (element.RenderTransform is not TranslateTransform { IsFrozen: false } shift)
            element.RenderTransform = shift = new TranslateTransform();
        Set(element, UIElement.OpacityProperty, 0);
        Set(shift, TranslateTransform.XProperty, Reduced ? 0 : fromX);
        Set(shift, TranslateTransform.YProperty, Reduced ? 0 : fromY);
        To(element, UIElement.OpacityProperty, 1, milliseconds * 0.8, delay: delay);
        To(shift, TranslateTransform.XProperty, 0, milliseconds, delay: delay);
        To(shift, TranslateTransform.YProperty, 0, milliseconds, delay: delay);
    }

    public static void Cascade(Panel panel, double fromX = 0, double fromY = 16, double step = 28)
    {
        var place = 0;
        foreach (var child in panel.Children.OfType<FrameworkElement>().Where(child => child.Visibility == Visibility.Visible).Take(MostInTurn))
            Enter(child, fromX, fromY, 380, place++ * step);
    }

    public static void Cascade(ItemsControl list, double fromX = 0, double fromY = 16, double step = 28)
    {
        for (int index = 0, place = 0; index < list.Items.Count && place < MostInTurn; index++)
            if (list.ItemContainerGenerator.ContainerFromIndex(index) is FrameworkElement item)
                Enter(item, fromX, fromY, 380, place++ * step);
    }

    private static IEasingFunction Frozen(EasingFunctionBase ease)
    {
        ease.Freeze();
        return ease;
    }
}
