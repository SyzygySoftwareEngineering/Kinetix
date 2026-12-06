using System.Windows.Controls;
using Kinetix.App.Helpers;

namespace Kinetix.App.Features.Updates;

public partial class UpdateRestartView : UserControl
{
    public UpdateRestartView()
    {
        InitializeComponent();
        Loaded += (_, _) => MotionBehavior.RunEntrance(CenterStack, durationMs: 280, offsetY: 6.0);
    }
}
