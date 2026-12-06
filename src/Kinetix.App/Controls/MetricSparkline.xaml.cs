using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Kinetix.App.Controls;

public partial class MetricSparkline : UserControl
{
    public static readonly DependencyProperty SamplesProperty =
        DependencyProperty.Register(nameof(Samples), typeof(IReadOnlyList<double>), typeof(MetricSparkline),
            new PropertyMetadata(null, OnSamplesChanged));

    public static readonly DependencyProperty MaxValueProperty =
        DependencyProperty.Register(nameof(MaxValue), typeof(double), typeof(MetricSparkline),
            new PropertyMetadata(100.0, OnSamplesChanged));

    public static readonly DependencyProperty StrokeBrushProperty =
        DependencyProperty.Register(nameof(StrokeBrush), typeof(Brush), typeof(MetricSparkline),
            new PropertyMetadata(CreateFrozenBrush(0x3B, 0x82, 0xF6)));

    public static readonly DependencyProperty FillStartColorProperty =
        DependencyProperty.Register(nameof(FillStartColor), typeof(Color), typeof(MetricSparkline),
            new PropertyMetadata(Color.FromArgb(0x52, 0x3B, 0x82, 0xF6), OnSamplesChanged));

    public IReadOnlyList<double>? Samples
    {
        get => (IReadOnlyList<double>?)GetValue(SamplesProperty);
        set => SetValue(SamplesProperty, value);
    }

    public double MaxValue
    {
        get => (double)GetValue(MaxValueProperty);
        set => SetValue(MaxValueProperty, value);
    }

    public Brush StrokeBrush
    {
        get => (Brush)GetValue(StrokeBrushProperty);
        set => SetValue(StrokeBrushProperty, value);
    }

    public Color FillStartColor
    {
        get => (Color)GetValue(FillStartColorProperty);
        set => SetValue(FillStartColorProperty, value);
    }

    public MetricSparkline()
    {
        InitializeComponent();
        SizeChanged += (_, _) => RenderGraph();
        Loaded += (_, _) => RenderGraph();
    }

    private static void OnSamplesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is MetricSparkline sparkline)
            sparkline.RenderGraph();
    }

    private void RenderGraph()
    {
        double w = PlotGrid.ActualWidth;
        double h = PlotGrid.ActualHeight;
        if (w <= 4 || h <= 4 || Samples is null || Samples.Count == 0)
        {
            LinePath.Data = null;
            AreaPath.Data = null;
            EndDot.Visibility = Visibility.Collapsed;
            return;
        }

        double max = MaxValue <= 0 ? 100.0 : MaxValue;
        double padTop = 6.0;
        double padBottom = 4.0;
        double usableH = Math.Max(4.0, h - padTop - padBottom);

        var pts = new List<Point>(Samples.Count);
        if (Samples.Count == 1)
        {
            double v = Math.Clamp(Samples[0] / max, 0.0, 1.0);
            double y = padTop + usableH * (1.0 - v);
            pts.Add(new Point(0, y));
            pts.Add(new Point(w, y));
        }
        else
        {
            double stepX = w / (Samples.Count - 1);
            for (int i = 0; i < Samples.Count; i++)
            {
                double v = Math.Clamp(Samples[i] / max, 0.0, 1.0);
                double x = i * stepX;
                double y = padTop + usableH * (1.0 - v);
                pts.Add(new Point(x, y));
            }
        }

        var lineFigure = new PathFigure { StartPoint = pts[0], IsClosed = false };
        var areaFigure = new PathFigure { StartPoint = new Point(pts[0].X, h), IsClosed = true };
        areaFigure.Segments.Add(new LineSegment(pts[0], isStroked: false));

        if (pts.Count == 2)
        {
            lineFigure.Segments.Add(new LineSegment(pts[1], isStroked: true));
            areaFigure.Segments.Add(new LineSegment(pts[1], isStroked: false));
        }
        else
        {
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Point p0 = pts[Math.Max(0, i - 1)];
                Point p1 = pts[i];
                Point p2 = pts[i + 1];
                Point p3 = pts[Math.Min(pts.Count - 1, i + 2)];

                Point cp1 = new(
                    p1.X + (p2.X - p0.X) / 6.0,
                    Math.Clamp(p1.Y + (p2.Y - p0.Y) / 6.0, padTop, h - padBottom));
                Point cp2 = new(
                    p2.X - (p3.X - p1.X) / 6.0,
                    Math.Clamp(p2.Y - (p3.Y - p1.Y) / 6.0, padTop, h - padBottom));

                lineFigure.Segments.Add(new BezierSegment(cp1, cp2, p2, isStroked: true));
                areaFigure.Segments.Add(new BezierSegment(cp1, cp2, p2, isStroked: false));
            }
        }

        areaFigure.Segments.Add(new LineSegment(new Point(pts[^1].X, h), isStroked: false));

        var lineGeom = new PathGeometry();
        lineGeom.Figures.Add(lineFigure);
        lineGeom.Freeze();
        LinePath.Data = lineGeom;

        var areaGeom = new PathGeometry();
        areaGeom.Figures.Add(areaFigure);
        areaGeom.Freeze();
        AreaPath.Data = areaGeom;

        var fillBrush = new LinearGradientBrush(
            FillStartColor,
            Color.FromArgb(0x00, FillStartColor.R, FillStartColor.G, FillStartColor.B),
            new Point(0, 0),
            new Point(0, 1));
        fillBrush.Freeze();
        AreaPath.Fill = fillBrush;

        var last = pts[^1];
        Canvas.SetLeft(EndDot, Math.Clamp(last.X - 3, 0, w - 6));
        Canvas.SetTop(EndDot, Math.Clamp(last.Y - 3, 0, h - 6));
        EndDot.Visibility = Visibility.Visible;
    }

    private static SolidColorBrush CreateFrozenBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}
