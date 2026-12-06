using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Kinetix.App.Helpers;
using Color = System.Windows.Media.Color;

namespace Kinetix.App.Controls;

public partial class PlasticToggleSwitch : System.Windows.Controls.UserControl
{
    public static readonly DependencyProperty IsCheckedProperty =
        DependencyProperty.Register(nameof(IsChecked), typeof(bool), typeof(PlasticToggleSwitch),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsCheckedChanged));

    public static readonly DependencyProperty AccessibleLabelProperty =
        DependencyProperty.Register(nameof(AccessibleLabel), typeof(string), typeof(PlasticToggleSwitch),
            new PropertyMetadata("Toggle"));

    public event RoutedEventHandler? Toggled;

    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    public string AccessibleLabel
    {
        get => (string)GetValue(AccessibleLabelProperty);
        set => SetValue(AccessibleLabelProperty, value);
    }

    private static readonly Color TrackOffColor = Color.FromRgb(0x30, 0x30, 0x30);
    private static readonly Color TrackOnColor = Color.FromRgb(0x9C, 0xB9, 0x8B);
    private static readonly Color BorderOffColor = Color.FromRgb(0x50, 0x50, 0x50);
    private static readonly Color BorderOnColor = Color.FromRgb(0xB0, 0xC8, 0x9F);

    public PlasticToggleSwitch()
    {
        InitializeComponent();
        MouseLeftButtonUp += OnMouseLeftButtonUp;
        KeyDown += OnKeyDownHandler;
        Loaded += (_, _) => UpdateVisualState(animate: false);
    }

    private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!IsEnabled) return;
        IsChecked = !IsChecked;
        Toggled?.Invoke(this, new RoutedEventArgs());
        e.Handled = true;
    }

    private void OnKeyDownHandler(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (!IsEnabled) return;
        if (e.Key is Key.Space or Key.Enter)
        {
            IsChecked = !IsChecked;
            Toggled?.Invoke(this, new RoutedEventArgs());
            e.Handled = true;
        }
    }

    private static void OnIsCheckedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PlasticToggleSwitch sw)
            sw.UpdateVisualState(animate: sw.IsLoaded);
    }

    private void UpdateVisualState(bool animate)
    {
        double targetX = IsChecked ? 19.0 : 0.0;
        Color targetTrack = IsChecked ? TrackOnColor : TrackOffColor;
        Color targetBorder = IsChecked ? BorderOnColor : BorderOffColor;

        if (!animate || MotionBehavior.IsReducedMotion || !SystemParameters.ClientAreaAnimation)
        {
            ThumbTransform.BeginAnimation(TranslateTransform.XProperty, null);
            ThumbTransform.X = targetX;
            Track.Background = new SolidColorBrush(targetTrack);
            Track.BorderBrush = new SolidColorBrush(targetBorder);
            return;
        }

        var duration = TimeSpan.FromMilliseconds(160);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        ThumbTransform.BeginAnimation(TranslateTransform.XProperty,
            new DoubleAnimation(targetX, duration) { EasingFunction = ease });

        var bgBrush = Track.Background as SolidColorBrush;
        if (bgBrush is null || bgBrush.IsFrozen)
        {
            bgBrush = new SolidColorBrush(IsChecked ? TrackOffColor : TrackOnColor);
            Track.Background = bgBrush;
        }
        bgBrush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(targetTrack, duration));

        var borderBrush = Track.BorderBrush as SolidColorBrush;
        if (borderBrush is null || borderBrush.IsFrozen)
        {
            borderBrush = new SolidColorBrush(IsChecked ? BorderOffColor : BorderOnColor);
            Track.BorderBrush = borderBrush;
        }
        borderBrush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(targetBorder, duration));
    }
}
