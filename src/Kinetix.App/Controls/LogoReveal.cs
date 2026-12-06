using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Kinetix.App.Helpers;

namespace Kinetix.App.Controls;

public sealed class LogoReveal : Viewbox
{
    public LogoReveal()
    {
        var canvas = new Canvas { Width = 604, Height = 640 };
        Child = canvas;
        var origins = new[] { new Point(0,36), new Point(320,0), new Point(0,356), new Point(320,320) };
        foreach (var origin in origins)
        {
            var pane = new Path
            {
                Data = Geometry.Parse("M76,0 H284 V208 L208,284 H0 V76 Z"),
                Fill = Brushes.White,
                RenderTransform = new TranslateTransform()
            };
            Canvas.SetLeft(pane, origin.X);
            Canvas.SetTop(pane, origin.Y);
            canvas.Children.Add(pane);
            pane.Loaded += (_, _) =>
            {
                if (MotionBehavior.IsReducedMotion || !SystemParameters.ClientAreaAnimation) return;
                var transform = (TranslateTransform)pane.RenderTransform;
                var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                transform.BeginAnimation(TranslateTransform.XProperty,
                    new DoubleAnimation(origin.X == 0 ? -80 : 80, 0, TimeSpan.FromMilliseconds(650)) { EasingFunction = ease });
                transform.BeginAnimation(TranslateTransform.YProperty,
                    new DoubleAnimation(origin.Y < 100 ? -50 : 50, 0, TimeSpan.FromMilliseconds(650)) { EasingFunction = ease });
                pane.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(450)));
            };
        }
    }
}
