using System.Windows;

namespace Kinetix.App.Controls;

public partial class KinetixLogo : System.Windows.Controls.UserControl
{
    public static readonly DependencyProperty SizeProperty =
        DependencyProperty.Register(nameof(Size), typeof(double), typeof(KinetixLogo), new PropertyMetadata(32.0));

    public double Size
    {
        get => (double)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    public KinetixLogo()
    {
        InitializeComponent();
    }
}
