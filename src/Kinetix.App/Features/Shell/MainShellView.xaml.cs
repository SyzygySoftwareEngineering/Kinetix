using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Kinetix.App.Helpers;
using Kinetix.Core.Models;

namespace Kinetix.App.Features.Shell;

public partial class MainShellView : UserControl
{
    private MainShellViewModel? _boundVm;

    public MainShellView()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            if (DataContext is MainShellViewModel vm && !ReferenceEquals(_boundVm, vm))
            {
                _boundVm = vm;
                vm.FocusSearchRequested += (_, _) =>
                {
                    SearchBox.Focus();
                    SearchBox.SelectAll();
                };
                vm.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(MainShellViewModel.CurrentRoute))
                    {
                        MoveActiveIndicator(animate: true);
                    }
                };
            }
            FilterPopup.DataContext = DataContext;
            MoveActiveIndicator(animate: false);
        };
        DataContextChanged += (_, _) => FilterPopup.DataContext = DataContext;
        SizeChanged += (_, _) => MoveActiveIndicator(animate: false);
    }

    private void MoveActiveIndicator(bool animate)
    {
        if (DataContext is not MainShellViewModel vm || !NavContainer.IsLoaded)
            return;

        FrameworkElement target = vm.CurrentRoute switch
        {
            AppRoute.Overview => NavOverview,
            AppRoute.Gallery or AppRoute.ModDetail => NavGallery,
            AppRoute.InstalledMods => NavInstalled,
            AppRoute.Updates => NavUpdates,
            AppRoute.Settings => NavSettings,
            AppRoute.About => NavAbout,
            _ => NavOverview
        };

        if (!target.IsLoaded)
            return;

        double targetY = target.TransformToAncestor(NavContainer).Transform(new Point(0, 0)).Y;

        if (!animate || MotionBehavior.IsReducedMotion || !SystemParameters.ClientAreaAnimation)
        {
            ActiveNavPillTransform.BeginAnimation(TranslateTransform.YProperty, null);
            ActiveBlueIndicatorTransform.BeginAnimation(TranslateTransform.YProperty, null);
            ActiveNavPillTransform.Y = targetY;
            ActiveBlueIndicatorTransform.Y = targetY;
            return;
        }

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var pillAnim = new DoubleAnimation(targetY, TimeSpan.FromMilliseconds(180)) { EasingFunction = ease };
        var barAnim = new DoubleAnimation(targetY, TimeSpan.FromMilliseconds(180)) { EasingFunction = ease };

        ActiveNavPillTransform.BeginAnimation(TranslateTransform.YProperty, pillAnim);
        ActiveBlueIndicatorTransform.BeginAnimation(TranslateTransform.YProperty, barAnim);
    }

    private void OnSidebarDragDelta(object sender, DragDeltaEventArgs e)
    {
        double next = Math.Clamp(SidebarColumn.ActualWidth + e.HorizontalChange, SidebarColumn.MinWidth, SidebarColumn.MaxWidth);
        SidebarColumn.Width = new GridLength(next);
    }

    private void OnSidebarDragCompleted(object sender, DragCompletedEventArgs e)
    {
        double current = SidebarColumn.ActualWidth;
        double[] stops = [224, 272, 320];
        double nearest = stops.MinBy(stop => Math.Abs(stop - current));
        if (Math.Abs(nearest - current) <= 14)
            SidebarColumn.Width = new GridLength(nearest);
    }

    private void OnFilterClick(object sender, RoutedEventArgs e)
    {
        FilterPopup.DataContext = DataContext;
        FilterPopup.IsOpen = !FilterPopup.IsOpen;
    }

    private void OnFilterDoneClick(object sender, RoutedEventArgs e) => FilterPopup.IsOpen = false;

    private void OnDownloadCardClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is MainShellViewModel vm)
        {
            vm.OpenDownloadQueueCommand.Execute(null);
        }
    }
}
