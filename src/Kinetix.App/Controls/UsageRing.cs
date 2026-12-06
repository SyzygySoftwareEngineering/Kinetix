using System.Windows;
using System.Windows.Media;

namespace Kinetix.App.Controls;

public sealed class UsageRing : FrameworkElement
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(double), typeof(UsageRing),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    protected override void OnRender(DrawingContext drawing)
    {
        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        var radius = Math.Max(0, Math.Min(ActualWidth, ActualHeight) / 2 - 4);
        drawing.DrawEllipse(null, new Pen((Brush)FindResource("BorderBrushSubtle"), 5), center, radius, radius);
        var fraction = double.IsFinite(Value) ? Math.Clamp(Value / 100, 0, 1) : 0;
        if (fraction <= 0) return;
        var pen = new Pen((Brush)FindResource("AccentBrush"), 5);
        if (fraction >= 1)
        {
            drawing.DrawEllipse(null, pen, center, radius, radius);
            return;
        }
        var angle = fraction * Math.PI * 2;
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(new Point(center.X, center.Y - radius), false, false);
            context.ArcTo(new Point(center.X + Math.Sin(angle) * radius, center.Y - Math.Cos(angle) * radius),
                new Size(radius, radius), 0, fraction > .5, SweepDirection.Clockwise, true, false);
        }
        geometry.Freeze();
        drawing.DrawGeometry(null, pen, geometry);
    }
}
