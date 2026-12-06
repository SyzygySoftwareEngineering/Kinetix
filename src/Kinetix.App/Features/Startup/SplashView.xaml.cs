using System.Windows.Controls;
using Kinetix.App.Helpers;

namespace Kinetix.App.Features.Startup;

public partial class SplashView : UserControl
{
    public SplashView()
    {
        InitializeComponent();
        Loaded += (_, _) => MotionBehavior.RunEntrance(CenterStack, durationMs: 340, offsetY: 8.0);
    }
}
