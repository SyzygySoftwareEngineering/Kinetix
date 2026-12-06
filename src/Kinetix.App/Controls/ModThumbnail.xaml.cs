using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Kinetix.App.Controls;

public partial class ModThumbnail : UserControl
{
    public static readonly DependencyProperty ThumbnailKeyProperty =
        DependencyProperty.Register(nameof(ThumbnailKey), typeof(string), typeof(ModThumbnail),
            new PropertyMetadata(string.Empty, OnKeyChanged));

    public string ThumbnailKey
    {
        get => (string)GetValue(ThumbnailKeyProperty);
        set => SetValue(ThumbnailKeyProperty, value);
    }

    private static readonly SolidColorBrush Surface = BrushFrom("#292929");
    private static readonly SolidColorBrush SurfaceAlt = BrushFrom("#333333");
    private static readonly SolidColorBrush BorderLine = BrushFrom("#454545");
    private static readonly SolidColorBrush Muted = BrushFrom("#969696");
    private static readonly SolidColorBrush Silver = BrushFrom("#B8B8B8");
    private static readonly SolidColorBrush Cobalt = BrushFrom("#9CB98B");
    private static readonly SolidColorBrush CobaltSoft = BrushFrom("#BCD0AE");
    private static readonly SolidColorBrush CobaltBg = BrushFrom("#30382C");

    public ModThumbnail()
    {
        InitializeComponent();
        Loaded += (_, _) => RenderArtwork();
    }

    private static void OnKeyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ModThumbnail thumb)
            thumb.RenderArtwork();
    }

    private void RenderArtwork()
    {
        ArtworkCanvas.Children.Clear();

        switch (ThumbnailKey)
        {
            case "transparent-taskbar":
                DrawWindowFrame(26, 18, 188, 99);

                AddRect(26, 93, 188, 24, 0, BrushFrom("#30382C"), Cobalt, 1);
                AddRect(44, 101, 14, 8, 2, CobaltSoft);
                AddRect(64, 101, 14, 8, 2, SurfaceAlt);
                AddRect(84, 101, 14, 8, 2, SurfaceAlt);
                AddRect(172, 102, 28, 6, 2, Muted);
                break;

            case "floating-dock":
                DrawWindowFrame(26, 16, 188, 96);
                AddRect(48, 86, 144, 26, 11, SurfaceAlt, Cobalt, 1.2);
                AddRect(62, 92, 14, 14, 4, CobaltBg, Cobalt, 1);
                AddRect(84, 92, 14, 14, 4, Surface, BorderLine, 1);
                AddRect(106, 92, 14, 14, 4, Surface, BorderLine, 1);
                AddRect(128, 92, 14, 14, 4, Surface, BorderLine, 1);
                AddRect(156, 94, 24, 10, 4, BrushFrom("#252525"), BorderLine, 0.8);
                AddEllipse(67, 107.5, 4, 3, CobaltSoft);
                break;

            case "classic-context-menu":
                AddRect(70, 14, 100, 107, 8, Surface, BorderLine, 1.2);
                AddRect(82, 26, 56, 6, 2, Silver);
                AddRect(82, 42, 72, 6, 2, Muted);
                AddRect(76, 56, 88, 18, 5, CobaltBg, Cobalt, 1);
                AddRect(82, 62, 60, 6, 2, CobaltSoft);
                AddRect(82, 82, 64, 6, 2, Muted);
                AddRect(82, 98, 48, 6, 2, Muted);
                break;

            case "snap-assist-pro":
                AddRect(24, 16, 92, 103, 7, Surface, Cobalt, 1.2);
                AddRect(124, 16, 92, 48, 7, SurfaceAlt, BorderLine, 1);
                AddRect(124, 71, 92, 48, 7, CobaltBg, CobaltSoft, 1);
                AddRect(34, 28, 36, 6, 2, CobaltSoft);
                AddRect(134, 28, 32, 6, 2, Muted);
                AddRect(134, 83, 40, 6, 2, CobaltSoft);
                break;

            case "explorer-compact-mode":
                DrawWindowFrame(24, 16, 192, 103);
                AddRect(24, 16, 56, 103, 0, BrushFrom("#252525"), BorderLine, 1);
                for (int i = 0; i < 5; i++)
                {
                    AddRect(34, 30 + i * 16, 36, 5, 2, i == 1 ? CobaltSoft : Muted);
                    AddRect(92, 30 + i * 16, 108, 5, 2, i == 1 ? Silver : SurfaceAlt);
                }
                break;

            case "taskbar-clock-seconds":
                AddRect(22, 40, 196, 55, 10, Surface, BorderLine, 1.2);
                AddRect(36, 59, 18, 18, 4, SurfaceAlt);
                AddRect(62, 59, 18, 18, 4, SurfaceAlt);
                AddRect(138, 50, 68, 35, 6, CobaltBg, Cobalt, 1);
                AddRect(150, 59, 44, 6, 2, CobaltSoft);
                AddRect(158, 71, 28, 5, 2, Silver);
                break;

            case "disable-windows-tips":
                AddRect(42, 20, 156, 95, 9, Surface, BorderLine, 1.2);
                for (int i = 0; i < 3; i++)
                {
                    double y = 33 + i * 26;
                    AddRect(54, y, 84, 7, 2, i == 0 ? Silver : Muted);
                    AddRect(154, y - 3, 30, 14, 7, i == 0 ? Cobalt : SurfaceAlt, BorderLine, 1);
                    AddEllipse(i == 0 ? 171 : 157, y, 8, 8, BrushFrom("#F2F2F2"));
                }
                break;

            case "explorer-developer-tweaks":
                DrawWindowFrame(24, 16, 192, 103);
                AddRect(38, 30, 164, 14, 4, SurfaceAlt);
                AddRect(44, 34, 70, 5, 2, CobaltSoft);
                for (int i = 0; i < 4; i++)
                {
                    double y = 52 + i * 15;
                    AddRect(38, y, 92, 5, 2, Silver);
                    AddRect(144, y, 26, 5, 2, i == 0 ? CobaltSoft : Muted);
                    AddRect(178, y, 24, 5, 2, Muted);
                }
                break;

            case "titlebar-accent-color":
                AddRect(28, 22, 124, 82, 8, BrushFrom("#252525"), BorderLine, 1);
                AddRect(82, 32, 130, 86, 8, Surface, Cobalt, 1.8);
                AddRect(94, 44, 56, 6, 2, CobaltSoft);
                AddRect(94, 58, 104, 44, 5, BrushFrom("#252525"));
                break;

            default:
                AddRect(62, 20, 116, 72, 9, Surface, BorderLine, 1.2);
                for (int row = 0; row < 2; row++)
                {
                    for (int col = 0; col < 3; col++)
                    {
                        bool active = row == 0 && col == 1;
                        AddRect(78 + col * 30, 34 + row * 24, 20, 16, 4,
                            active ? CobaltBg : SurfaceAlt,
                            active ? Cobalt : BorderLine,
                            1);
                    }
                }
                AddRect(42, 100, 156, 18, 5, SurfaceAlt, BorderLine, 1);
                AddRect(156, 105, 28, 8, 2, CobaltSoft);
                break;
        }
    }

    private void DrawWindowFrame(double x, double y, double w, double h)
    {
        AddRect(x, y, w, h, 8, Surface, BorderLine, 1.2);
    }

    private void AddRect(double x, double y, double w, double h, double radius, Brush fill, Brush? stroke = null, double strokeThickness = 0)
    {
        var rect = new Rectangle
        {
            Width = w,
            Height = h,
            RadiusX = radius,
            RadiusY = radius,
            Fill = fill,
            Stroke = stroke,
            StrokeThickness = strokeThickness
        };
        Canvas.SetLeft(rect, x);
        Canvas.SetTop(rect, y);
        ArtworkCanvas.Children.Add(rect);
    }

    private void AddEllipse(double x, double y, double w, double h, Brush fill)
    {
        var el = new Ellipse { Width = w, Height = h, Fill = fill };
        Canvas.SetLeft(el, x);
        Canvas.SetTop(el, y);
        ArtworkCanvas.Children.Add(el);
    }

    private void AddLine(double x1, double y1, double x2, double y2, Brush stroke, double thickness)
    {
        ArtworkCanvas.Children.Add(new Line
        {
            X1 = x1,
            Y1 = y1,
            X2 = x2,
            Y2 = y2,
            Stroke = stroke,
            StrokeThickness = thickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round
        });
    }

    private static SolidColorBrush BrushFrom(string hex)
    {
        var b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        b.Freeze();
        return b;
    }
}
