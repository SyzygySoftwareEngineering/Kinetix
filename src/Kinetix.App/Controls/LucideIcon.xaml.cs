using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Kinetix.App.Controls;

public partial class LucideIcon : System.Windows.Controls.UserControl
{
    public static readonly DependencyProperty IconKeyProperty =
        DependencyProperty.Register(nameof(IconKey), typeof(string), typeof(LucideIcon),
            new PropertyMetadata(string.Empty, OnIconKeyChanged));

    public static readonly DependencyProperty IconSizeProperty =
        DependencyProperty.Register(nameof(IconSize), typeof(double), typeof(LucideIcon),
            new PropertyMetadata(18.0));

    public static readonly DependencyProperty StrokeBrushProperty =
        DependencyProperty.Register(nameof(StrokeBrush), typeof(System.Windows.Media.Brush), typeof(LucideIcon),
            new PropertyMetadata(System.Windows.Media.Brushes.White));

    public static readonly DependencyProperty StrokeThicknessProperty =
        DependencyProperty.Register(nameof(StrokeThickness), typeof(double), typeof(LucideIcon),
            new PropertyMetadata(1.75));

    public string IconKey
    {
        get => (string)GetValue(IconKeyProperty);
        set => SetValue(IconKeyProperty, value);
    }

    public double IconSize
    {
        get => (double)GetValue(IconSizeProperty);
        set => SetValue(IconSizeProperty, value);
    }

    public System.Windows.Media.Brush StrokeBrush
    {
        get => (System.Windows.Media.Brush)GetValue(StrokeBrushProperty);
        set => SetValue(StrokeBrushProperty, value);
    }

    public double StrokeThickness
    {
        get => (double)GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    public LucideIcon()
    {
        InitializeComponent();
        Loaded += (_, _) => UpdateGeometry();
    }

    private static void OnIconKeyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is LucideIcon icon)
            icon.UpdateGeometry();
    }

    private void UpdateGeometry()
    {
        if (string.IsNullOrWhiteSpace(IconKey))
        {
            IconPath.Data = null;
            return;
        }

        if (TryFindResource(IconKey) is Geometry geom)
        {
            IconPath.Data = geom;
        }
    }
}
