using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Kinetix.App.Helpers;

namespace Kinetix.App.Controls;

public sealed class SkeletonCards : UserControl
{
    public SkeletonCards()
    {
        IsHitTestVisible = false;
        System.Windows.Automation.AutomationProperties.SetName(this, "Loading page");
        var panel = new StackPanel { Margin = new Thickness(24) };
        for (var index = 0; index < 4; index++)
        {
            var row = new StackPanel { Margin = new Thickness(20) };
            row.Children.Add(new Border { Height = 14, Width = 180, HorizontalAlignment = HorizontalAlignment.Left,
                Background = (Brush)FindResource("BorderHighlightBrush"), CornerRadius = new CornerRadius(4) });
            row.Children.Add(new Border { Height = 10, Margin = new Thickness(0,14,60,0),
                Background = (Brush)FindResource("BorderBrushSubtle"), CornerRadius = new CornerRadius(4) });
            panel.Children.Add(new Border { Child = row, Height = 100, Margin = new Thickness(0,0,0,14),
                CornerRadius = new CornerRadius(8), Background = (Brush)FindResource("SurfaceBrush") });
        }
        Content = panel;
        IsVisibleChanged += (_, _) =>
        {
            BeginAnimation(OpacityProperty, null);
            if (IsVisible && !MotionBehavior.IsReducedMotion && SystemParameters.ClientAreaAnimation)
                BeginAnimation(OpacityProperty, new DoubleAnimation(.45, 1, TimeSpan.FromMilliseconds(700))
                { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
        };
        Unloaded += (_, _) => BeginAnimation(OpacityProperty, null);
    }
}
