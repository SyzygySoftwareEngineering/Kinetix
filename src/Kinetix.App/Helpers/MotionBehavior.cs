using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Kinetix.App.Helpers;

public static class MotionBehavior
{
    public static bool IsReducedMotion { get; set; }

    public static readonly DependencyProperty AnimateEntranceOnChangeProperty =
        DependencyProperty.RegisterAttached(
            "AnimateEntranceOnChange",
            typeof(object),
            typeof(MotionBehavior),
            new PropertyMetadata(null, OnAnimateEntranceChanged));

    public static void SetAnimateEntranceOnChange(DependencyObject obj, object? value)
        => obj.SetValue(AnimateEntranceOnChangeProperty, value);

    public static object? GetAnimateEntranceOnChange(DependencyObject obj)
        => obj.GetValue(AnimateEntranceOnChangeProperty);

    public static readonly DependencyProperty SlideOffsetYProperty =
        DependencyProperty.RegisterAttached(
            "SlideOffsetY",
            typeof(double),
            typeof(MotionBehavior),
            new PropertyMetadata(6.0));

    public static void SetSlideOffsetY(DependencyObject obj, double value)
        => obj.SetValue(SlideOffsetYProperty, value);

    public static double GetSlideOffsetY(DependencyObject obj)
        => (double)obj.GetValue(SlideOffsetYProperty);

    public static readonly DependencyProperty DurationMsProperty =
        DependencyProperty.RegisterAttached(
            "DurationMs",
            typeof(int),
            typeof(MotionBehavior),
            new PropertyMetadata(210));

    public static void SetDurationMs(DependencyObject obj, int value)
        => obj.SetValue(DurationMsProperty, value);

    public static int GetDurationMs(DependencyObject obj)
        => (int)obj.GetValue(DurationMsProperty);

    private static void OnAnimateEntranceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element)
            return;

        if (IsReducedMotion || !SystemParameters.ClientAreaAnimation)
        {
            element.Opacity = 1.0;
            if (element.RenderTransform is TranslateTransform tt)
                tt.Y = 0;
            return;
        }

        double offset = GetSlideOffsetY(element);
        int durationMs = GetDurationMs(element);

        if (element.RenderTransform is not TranslateTransform translate)
        {
            translate = new TranslateTransform(0, 0);
            element.RenderTransform = translate;
        }

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var duration = TimeSpan.FromMilliseconds(durationMs);

        var opacityAnim = new DoubleAnimation(0.0, 1.0, duration) { EasingFunction = ease };
        var yAnim = new DoubleAnimation(offset, 0.0, duration) { EasingFunction = ease };

        element.BeginAnimation(UIElement.OpacityProperty, opacityAnim);
        translate.BeginAnimation(TranslateTransform.YProperty, yAnim);
    }

    public static void RunEntrance(FrameworkElement element, int durationMs = 220, double offsetY = 6.0)
    {
        if (IsReducedMotion || !SystemParameters.ClientAreaAnimation)
        {
            element.Opacity = 1.0;
            if (element.RenderTransform is TranslateTransform t)
                t.Y = 0;
            return;
        }

        if (element.RenderTransform is not TranslateTransform translate)
        {
            translate = new TranslateTransform(0, 0);
            element.RenderTransform = translate;
        }

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var duration = TimeSpan.FromMilliseconds(durationMs);
        element.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, 1.0, duration) { EasingFunction = ease });
        translate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(offsetY, 0.0, duration) { EasingFunction = ease });
    }
}
