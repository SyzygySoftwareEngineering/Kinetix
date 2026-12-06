using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Kinetix.Core.Models;

namespace Kinetix.App.Features.Dock;

public partial class FloatingDockWindow : Window
{
    private readonly DispatcherTimer refreshTmr;
    private FloatingDockOptions curOpts = new();
    private IntPtr dockHwnd;
    private string lastWinSig = string.Empty;
    private bool isAutoHidden;
    private Action<string>? onQuickStyleSwitch;

    public FloatingDockWindow(Action<string>? quickStyleSwitch = null)
    {
        onQuickStyleSwitch = quickStyleSwitch;
        InitializeComponent();

        SourceInitialized += OnDockSourceInitialized;
        SizeChanged += (_, _) => RepositionDock();
        MouseRightButtonUp += OnDockSurfaceRightClick;

        refreshTmr = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(450)
        };
        refreshTmr.Tick += (_, _) => OnRefreshTick();
    }

    public void ApplyOptions(FloatingDockOptions options)
    {
        curOpts = options;
        ApplyVisualTheme(options);
        UpdateClock();
        lastWinSig = string.Empty;
        RefreshAppItems(force: true);
        RepositionDock();

        if (!refreshTmr.IsEnabled)
            refreshTmr.Start();
    }

    public void StopDock()
    {
        refreshTmr.Stop();
        Close();
    }

    private void OnDockSourceInitialized(object? sender, EventArgs e)
    {
        dockHwnd = new WindowInteropHelper(this).Handle;
        Win32DockHelper.ApplyDockWindowExStyles(dockHwnd);
        Win32DockHelper.ShowTopmostNoActivate(dockHwnd);
        RepositionDock();
    }

    private void OnRefreshTick()
    {
        UpdateClock();
        RefreshAppItems(force: false);
        UpdateAutoHideState();
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;
        bool industrial = string.Equals(curOpts.Style, "Industrial Strip", StringComparison.OrdinalIgnoreCase);
        ClockText.Text = industrial ? now.ToString("HH:mm:ss") : now.ToString("HH:mm");
        DateText.Text = now.ToString("MMM dd").ToUpperInvariant();
    }

    private void UpdateAutoHideState()
    {
        if (!curOpts.AutoHideOnMaximized || dockHwnd == IntPtr.Zero)
        {
            SetHiddenState(false);
            return;
        }

        bool hideNow = Win32DockHelper.ShouldAutoHide(dockHwnd, curOpts.Position);
        SetHiddenState(hideNow);
    }

    private void SetHiddenState(bool hidden)
    {
        if (isAutoHidden == hidden)
            return;

        isAutoHidden = hidden;
        double targetOp = hidden ? 0.06 : 1.0;
        double slideOffset = hidden
            ? (string.Equals(curOpts.Position, "Top", StringComparison.OrdinalIgnoreCase) ? -14 : 14)
            : 0;

        var fade = new DoubleAnimation(targetOp, TimeSpan.FromMilliseconds(180));
        var slide = new DoubleAnimation(slideOffset, TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        DockRootGrid.BeginAnimation(OpacityProperty, fade);
        DockSlideTransform.BeginAnimation(TranslateTransform.YProperty, slide);
    }

    private void RefreshAppItems(bool force)
    {
        var running = Win32DockHelper.GetOpenWindows(dockHwnd);
        var pinned = Win32DockHelper.GetPinnedDefaults();

        var sigBuilder = new System.Text.StringBuilder();
        sigBuilder.Append(curOpts.Style).Append('|').Append(curOpts.IconSize).Append('|');
        foreach (var w in running)
        {
            sigBuilder.Append(w.Hwnd).Append(':').Append(w.IsActive).Append(':').Append(w.IsMinimized).Append(';');
        }

        string sig = sigBuilder.ToString();
        if (!force && sig == lastWinSig)
            return;

        lastWinSig = sig;

        var matchedPinnedHwnds = new HashSet<IntPtr>();
        PinnedIconsPanel.Children.Clear();
        RunningIconsPanel.Children.Clear();

        foreach (var p in pinned)
        {
            var runningMatch = running.FirstOrDefault(r =>
                !string.IsNullOrWhiteSpace(r.ProcessPath) &&
                !string.IsNullOrWhiteSpace(p.ProcessPath) &&
                string.Equals(
                    System.IO.Path.GetFileName(r.ProcessPath),
                    System.IO.Path.GetFileName(p.ProcessPath),
                    StringComparison.OrdinalIgnoreCase));

            if (runningMatch is not null)
                matchedPinnedHwnds.Add(runningMatch.Hwnd);

            var entry = runningMatch is not null
                ? new DockAppEntry
                {
                    Hwnd = runningMatch.Hwnd,
                    Title = p.Title,
                    ProcessPath = runningMatch.ProcessPath,
                    LaunchTarget = p.LaunchTarget,
                    IsPinned = true,
                    IsRunning = true,
                    IsActive = runningMatch.IsActive,
                    IsMinimized = runningMatch.IsMinimized,
                    Icon = runningMatch.Icon ?? p.Icon
                }
                : p;

            PinnedIconsPanel.Children.Add(BuildAppIconElement(entry));
        }

        var unpinnedRunning = running.Where(r => !matchedPinnedHwnds.Contains(r.Hwnd)).ToList();
        PinnedRunningDivider.Visibility = unpinnedRunning.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        foreach (var r in unpinnedRunning)
        {
            RunningIconsPanel.Children.Add(BuildAppIconElement(r));
        }
    }

    private UIElement BuildAppIconElement(DockAppEntry entry)
    {
        int sz = curOpts.IconSize;
        int btnW = sz + 12;
        int btnH = sz + 14;
        bool isGlass = string.Equals(curOpts.Style, "Frosted Glass", StringComparison.OrdinalIgnoreCase);
        bool isIndustrial = string.Equals(curOpts.Style, "Industrial Strip", StringComparison.OrdinalIgnoreCase);
        double corner = isGlass ? 13 : (isIndustrial ? 5 : 10);

        var scaleTf = new ScaleTransform(1.0, 1.0);
        var transTf = new TranslateTransform(0, 0);
        var tfGroup = new TransformGroup();
        tfGroup.Children.Add(scaleTf);
        tfGroup.Children.Add(transTf);

        var iconVisual = new Grid
        {
            Width = sz,
            Height = sz,
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = tfGroup
        };

        var tileBg = new Border
        {
            Width = sz,
            Height = sz,
            CornerRadius = new CornerRadius(corner),
            Background = entry.IsActive
                ? MakeBrush(isGlass ? "#3360A5FA" : "#1C2942")
                : MakeBrush(isIndustrial ? "#171A21" : "#1E222B"),
            BorderBrush = entry.IsActive
                ? MakeBrush("#9CB98B")
                : MakeBrush(isGlass ? "#36FFFFFF" : "#2B313D"),
            BorderThickness = new Thickness(1)
        };

        if (entry.Icon is not null)
        {
            double imgSz = Math.Round(sz * 0.68);
            var img = new Image
            {
                Source = entry.Icon,
                Width = imgSz,
                Height = imgSz,
                Stretch = Stretch.Uniform
            };
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            tileBg.Child = img;
        }
        else
        {
            string letter = string.IsNullOrWhiteSpace(entry.Title) ? "A" : entry.Title[..1].ToUpperInvariant();
            tileBg.Child = new TextBlock
            {
                Text = letter,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = MakeBrush("#ECEEF2"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        iconVisual.Children.Add(tileBg);

        UIElement indicator;
        if (isGlass)
        {
            indicator = new Ellipse
            {
                Width = entry.IsActive ? 6 : 4,
                Height = entry.IsActive ? 6 : 4,
                Margin = new Thickness(0, 3, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Center,
                Fill = entry.IsActive ? MakeBrush("#BCD0AE") : MakeBrush("#B8B8B8"),
                Visibility = entry.IsRunning ? Visibility.Visible : Visibility.Hidden
            };
        }
        else
        {
            indicator = new Border
            {
                Width = entry.IsActive ? 16 : 6,
                Height = isIndustrial ? 2 : 3,
                CornerRadius = new CornerRadius(isIndustrial ? 0 : 1.5),
                Margin = new Thickness(0, 3, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Center,
                Background = entry.IsActive ? MakeBrush("#9CB98B") : MakeBrush("#6C727F"),
                Visibility = entry.IsRunning ? Visibility.Visible : Visibility.Hidden
            };
        }

        var stack = new StackPanel
        {
            Orientation = Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        stack.Children.Add(iconVisual);
        stack.Children.Add(indicator);

        var btn = new Button
        {
            Width = btnW,
            Height = btnH,
            Margin = new Thickness(2, 0, 2, 0),
            Style = (Style)Resources["DockIconButtonStyle"],
            Tag = corner,
            Content = stack,
            ToolTip = BuildTooltip(entry)
        };

        btn.MouseEnter += (_, _) =>
        {
            if (curOpts.HoverZoom)
            {
                double liftY = string.Equals(curOpts.Position, "Top", StringComparison.OrdinalIgnoreCase) ? 6 : -6;
                var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                scaleTf.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.18, TimeSpan.FromMilliseconds(120)) { EasingFunction = ease });
                scaleTf.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.18, TimeSpan.FromMilliseconds(120)) { EasingFunction = ease });
                transTf.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(liftY, TimeSpan.FromMilliseconds(120)) { EasingFunction = ease });
            }
            tileBg.BorderBrush = MakeBrush("#BCD0AE");
        };

        btn.MouseLeave += (_, _) =>
        {
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            scaleTf.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(140)) { EasingFunction = ease });
            scaleTf.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(140)) { EasingFunction = ease });
            transTf.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(140)) { EasingFunction = ease });
            tileBg.BorderBrush = entry.IsActive ? MakeBrush("#9CB98B") : MakeBrush(isGlass ? "#36FFFFFF" : "#2B313D");
        };

        btn.Click += (_, _) => HandleAppClick(entry);
        btn.MouseRightButtonUp += (_, e) =>
        {
            e.Handled = true;
            OpenItemContextMenu(btn, entry);
        };

        return btn;
    }

    private ToolTip BuildTooltip(DockAppEntry entry) => new()
    {
        Content = entry.IsRunning ? entry.Title : $"{entry.Title} (Pinned)",
        Style = (Style)Resources["DockTooltipStyle"]
    };

    private void HandleAppClick(DockAppEntry entry)
    {
        if (string.Equals(entry.Title, "Kinetix", StringComparison.OrdinalIgnoreCase) && Application.Current?.MainWindow is not null)
        {
            var mw = Application.Current.MainWindow;
            if (mw.WindowState == WindowState.Minimized)
                mw.WindowState = WindowState.Normal;
            mw.Activate();
            mw.Focus();
            return;
        }

        if (entry.IsRunning && entry.Hwnd != IntPtr.Zero)
        {
            Win32DockHelper.FocusOrToggleWindow(entry.Hwnd);
            Dispatcher.BeginInvoke(DispatcherPriority.Background, () => RefreshAppItems(force: true));
            return;
        }

        if (!string.IsNullOrWhiteSpace(entry.LaunchTarget))
            Win32DockHelper.LaunchProcess(entry.LaunchTarget);
    }

    private void OpenItemContextMenu(FrameworkElement anchor, DockAppEntry entry)
    {
        var menu = new ContextMenu
        {
            Style = (Style)Resources["DockContextMenuStyle"],
            PlacementTarget = anchor
        };

        if (entry.IsRunning && entry.Hwnd != IntPtr.Zero)
        {
            var focusMi = new MenuItem
            {
                Header = entry.IsActive && !entry.IsMinimized ? "Minimize Window" : "Focus Window",
                Style = (Style)Resources["DockMenuItemStyle"]
            };
            focusMi.Click += (_, _) => HandleAppClick(entry);
            menu.Items.Add(focusMi);

            var closeMi = new MenuItem
            {
                Header = "Close Window",
                Style = (Style)Resources["DockMenuItemStyle"]
            };
            closeMi.Click += (_, _) =>
            {
                Win32DockHelper.CloseWindow(entry.Hwnd);
                Dispatcher.BeginInvoke(DispatcherPriority.Background, () => RefreshAppItems(force: true));
            };
            menu.Items.Add(closeMi);
        }
        else if (!string.IsNullOrWhiteSpace(entry.LaunchTarget))
        {
            var launchMi = new MenuItem
            {
                Header = $"Open {entry.Title}",
                Style = (Style)Resources["DockMenuItemStyle"]
            };
            launchMi.Click += (_, _) => Win32DockHelper.LaunchProcess(entry.LaunchTarget);
            menu.Items.Add(launchMi);
        }

        var openKinetix = new MenuItem
        {
            Header = "Open Kinetix Settings",
            Style = (Style)Resources["DockMenuItemStyle"]
        };
        openKinetix.Click += (_, _) => BringKinetixToFront();
        menu.Items.Add(openKinetix);

        menu.IsOpen = true;
    }

    private void OnDockSurfaceRightClick(object sender, MouseButtonEventArgs e)
    {
        if (e.Handled)
            return;

        var menu = new ContextMenu
        {
            Style = (Style)Resources["DockContextMenuStyle"],
            PlacementTarget = DockRootGrid
        };

        string[] styles = ["Plastic Morphism", "Frosted Glass", "Split Island", "Industrial Strip"];
        foreach (string stl in styles)
        {
            bool active = string.Equals(curOpts.Style, stl, StringComparison.OrdinalIgnoreCase);
            var mi = new MenuItem
            {
                Header = active ? $"✓  {stl}" : $"    {stl}",
                Style = (Style)Resources["DockMenuItemStyle"]
            };
            mi.Click += (_, _) =>
            {
                var updated = new FloatingDockOptions
                {
                    Style = stl,
                    Position = curOpts.Position,
                    IconSize = curOpts.IconSize,
                    OpacityPercent = curOpts.OpacityPercent,
                    EdgeMargin = curOpts.EdgeMargin,
                    HoverZoom = curOpts.HoverZoom,
                    ShowClock = curOpts.ShowClock,
                    AutoHideOnMaximized = curOpts.AutoHideOnMaximized,
                    HideNativeTaskbar = curOpts.HideNativeTaskbar
                };
                ApplyOptions(updated);
                onQuickStyleSwitch?.Invoke(stl);
            };
            menu.Items.Add(mi);
        }

        var openKinetix = new MenuItem
        {
            Header = "Open Kinetix Window",
            Style = (Style)Resources["DockMenuItemStyle"]
        };
        openKinetix.Click += (_, _) => BringKinetixToFront();
        menu.Items.Add(openKinetix);

        menu.IsOpen = true;
    }

    private static void BringKinetixToFront()
    {
        if (Application.Current?.MainWindow is null)
            return;
        var mw = Application.Current.MainWindow;
        if (mw.WindowState == WindowState.Minimized)
            mw.WindowState = WindowState.Normal;
        mw.Activate();
        mw.Focus();
    }

    private void StartButton_Click(object sender, RoutedEventArgs e) => Win32DockHelper.OpenStartMenu();

    private void VolumeButton_Click(object sender, RoutedEventArgs e) => Win32DockHelper.ToggleMute(dockHwnd);

    private void VolumeButton_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        Win32DockHelper.AdjustVolume(dockHwnd, e.Delta);
        e.Handled = true;
    }

    private void ApplyVisualTheme(FloatingDockOptions opts)
    {
        double alphaFactor = Math.Clamp(opts.OpacityPercent, 45, 100) / 100.0;
        byte baseAlpha = (byte)Math.Round(alphaFactor * 255);
        RightIslandBorder.Visibility = opts.ShowClock ? Visibility.Visible : Visibility.Collapsed;

        bool isSplit = string.Equals(opts.Style, "Split Island", StringComparison.OrdinalIgnoreCase);
        bool isGlass = string.Equals(opts.Style, "Frosted Glass", StringComparison.OrdinalIgnoreCase);
        bool isIndustrial = string.Equals(opts.Style, "Industrial Strip", StringComparison.OrdinalIgnoreCase);

        if (isSplit)
        {
            OuterDockShell.Background = Brushes.Transparent;
            OuterDockShell.BorderThickness = new Thickness(0);
            OuterDockShell.Padding = new Thickness(0);
            OuterDockShell.Effect = null;
            OuterTopSpecLine.Visibility = Visibility.Collapsed;

            LeftDivider.Visibility = Visibility.Collapsed;
            RightDivider.Visibility = Visibility.Collapsed;

            var islandBrush = MakeLinear(ColorWithAlpha(0x16, 0x19, 0x22, baseAlpha), ColorWithAlpha(0x12, 0x14, 0x1B, baseAlpha));
            var islandBorder = MakeBrush("#2E3544");
            var islandShadow = new DropShadowEffect { Color = Colors.Black, BlurRadius = 18, ShadowDepth = 5, Opacity = 0.55 };

            LeftIslandBorder.Background = islandBrush;
            LeftIslandBorder.BorderBrush = islandBorder;
            LeftIslandBorder.BorderThickness = new Thickness(1);
            LeftIslandBorder.CornerRadius = new CornerRadius(18);
            LeftIslandBorder.Padding = new Thickness(6);
            LeftIslandBorder.Margin = new Thickness(0, 0, 10, 0);
            LeftIslandBorder.Effect = islandShadow;

            CenterIslandBorder.Background = islandBrush;
            CenterIslandBorder.BorderBrush = islandBorder;
            CenterIslandBorder.BorderThickness = new Thickness(1);
            CenterIslandBorder.CornerRadius = new CornerRadius(20);
            CenterIslandBorder.Padding = new Thickness(8, 5, 8, 5);
            CenterIslandBorder.Effect = islandShadow;

            RightIslandBorder.Background = islandBrush;
            RightIslandBorder.BorderBrush = islandBorder;
            RightIslandBorder.BorderThickness = new Thickness(1);
            RightIslandBorder.CornerRadius = new CornerRadius(18);
            RightIslandBorder.Padding = new Thickness(12, 6, 12, 6);
            RightIslandBorder.Margin = new Thickness(10, 0, 0, 0);
            RightIslandBorder.Effect = islandShadow;

            ClockText.FontFamily = (FontFamily)Application.Current.Resources["InterFont"];
            return;
        }

        LeftIslandBorder.Background = Brushes.Transparent;
        LeftIslandBorder.BorderThickness = new Thickness(0);
        LeftIslandBorder.Margin = new Thickness(0);
        LeftIslandBorder.Padding = new Thickness(2);
        LeftIslandBorder.Effect = null;

        CenterIslandBorder.Background = Brushes.Transparent;
        CenterIslandBorder.BorderThickness = new Thickness(0);
        CenterIslandBorder.Padding = new Thickness(2);
        CenterIslandBorder.Effect = null;

        RightIslandBorder.Background = Brushes.Transparent;
        RightIslandBorder.BorderThickness = new Thickness(0);
        RightIslandBorder.Margin = new Thickness(0);
        RightIslandBorder.Padding = new Thickness(6, 2, 6, 2);
        RightIslandBorder.Effect = null;

        LeftDivider.Visibility = Visibility.Visible;
        RightDivider.Visibility = opts.ShowClock ? Visibility.Visible : Visibility.Collapsed;
        OuterDockShell.BorderThickness = new Thickness(1);
        OuterDockShell.Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 22, ShadowDepth = 6, Opacity = 0.58 };

        if (isGlass)
        {
            byte glassTop = (byte)Math.Round(alphaFactor * 208);
            byte glassBot = (byte)Math.Round(alphaFactor * 176);
            OuterDockShell.Background = MakeLinear(ColorWithAlpha(0x18, 0x20, 0x2D, glassTop), ColorWithAlpha(0x10, 0x15, 0x20, glassBot));
            OuterDockShell.BorderBrush = MakeBrush("#42FFFFFF");
            OuterDockShell.CornerRadius = new CornerRadius(24);
            OuterDockShell.Padding = new Thickness(10, 6, 10, 6);
            OuterTopSpecLine.Visibility = Visibility.Visible;
            OuterTopSpecLine.Height = 1;
            OuterTopSpecLine.Margin = new Thickness(18, 0, 18, 0);
            OuterTopSpecLine.Background = MakeBrush("#2EFFFFFF");
            ClockText.FontFamily = (FontFamily)Application.Current.Resources["InterFont"];
        }
        else if (isIndustrial)
        {
            OuterDockShell.Background = MakeBrush(ColorWithAlpha(0x11, 0x13, 0x18, baseAlpha));
            OuterDockShell.BorderBrush = MakeBrush("#2A2F3A");
            OuterDockShell.CornerRadius = new CornerRadius(6);
            OuterDockShell.Padding = new Thickness(8, 5, 8, 5);
            OuterTopSpecLine.Visibility = Visibility.Visible;
            OuterTopSpecLine.Height = 2;
            OuterTopSpecLine.Margin = new Thickness(0);
            OuterTopSpecLine.Background = MakeBrush("#9CB98B");
            ClockText.FontFamily = (FontFamily)Application.Current.Resources["JetBrainsMonoFont"];
        }
        else
        {
            OuterDockShell.Background = MakeLinear(ColorWithAlpha(0x1A, 0x1D, 0x24, baseAlpha), ColorWithAlpha(0x13, 0x15, 0x1A, baseAlpha));
            OuterDockShell.BorderBrush = MakeBrush("#454545");
            OuterDockShell.CornerRadius = new CornerRadius(16);
            OuterDockShell.Padding = new Thickness(8, 6, 8, 6);
            OuterTopSpecLine.Visibility = Visibility.Visible;
            OuterTopSpecLine.Height = 1;
            OuterTopSpecLine.Margin = new Thickness(12, 0, 12, 0);
            OuterTopSpecLine.Background = MakeBrush("#1EFFFFFF");
            ClockText.FontFamily = (FontFamily)Application.Current.Resources["InterFont"];
        }
    }

    private void RepositionDock()
    {
        if (ActualWidth <= 0 || ActualHeight <= 0)
            return;

        double scrW = SystemParameters.PrimaryScreenWidth;
        double scrH = SystemParameters.PrimaryScreenHeight;
        var work = SystemParameters.WorkArea;

        Left = Math.Round((scrW - ActualWidth) / 2.0);

        bool isTop = string.Equals(curOpts.Position, "Top", StringComparison.OrdinalIgnoreCase);
        if (isTop)
        {
            Top = curOpts.EdgeMargin - 12;
        }
        else
        {
            double bottomAnchor = curOpts.HideNativeTaskbar ? scrH : work.Bottom;
            Top = Math.Round(bottomAnchor - ActualHeight - curOpts.EdgeMargin + 12);
        }
    }

    private static SolidColorBrush MakeBrush(string hex)
    {
        var b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        b.Freeze();
        return b;
    }

    private static SolidColorBrush MakeBrush(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    private static LinearGradientBrush MakeLinear(Color top, Color bottom)
    {
        var g = new LinearGradientBrush(top, bottom, new Point(0, 0), new Point(0, 1));
        g.Freeze();
        return g;
    }

    private static Color ColorWithAlpha(byte r, byte g, byte b, byte a) => Color.FromArgb(a, r, g, b);
}
