using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media.Animation;
using Kinetix.App.Helpers;
using System.Windows.Controls;
using System.Windows.Media;
using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;

namespace Kinetix.App.Controls;

public partial class ToastOverlay : UserControl
{
    private INotificationService? _notificationService;
    private readonly ObservableCollection<ToastItemView> visibleToasts = [];

    public sealed class ToastItemView
    {
        public Guid Id { get; init; }
        public string Title { get; init; } = string.Empty;
        public string Message { get; init; } = string.Empty;
        public Brush AccentBrush { get; init; } = Brushes.Gray;
    }

    public ToastOverlay()
    {
        InitializeComponent();
        ToastsList.ItemsSource = visibleToasts;
    }

    public void Bind(INotificationService notificationService)
    {
        _notificationService = notificationService;
        _notificationService.ToastsChanged += (_, _) => Dispatcher.InvokeAsync(Refresh);
        Refresh();
    }

    private void Refresh()
    {
        if (_notificationService is null)
            return;

        var active = _notificationService.ActiveToasts;
        foreach (var old in visibleToasts.Where(item => active.All(toast => toast.Id != item.Id)).ToList())
        {
            var container = ToastsList.ItemContainerGenerator.ContainerFromItem(old) as FrameworkElement;
            if (container is null || MotionBehavior.IsReducedMotion || !SystemParameters.ClientAreaAnimation)
            {
                visibleToasts.Remove(old);
                continue;
            }
            var exit = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(150));
            exit.Completed += (_, _) => visibleToasts.Remove(old);
            container.BeginAnimation(OpacityProperty, exit);
        }
        foreach (var toast in active.Where(toast => visibleToasts.All(item => item.Id != toast.Id)))
        {
            visibleToasts.Add(new ToastItemView
            {
                Id = toast.Id,
                Title = toast.Title,
                Message = toast.Message,
                AccentBrush = toast.Severity switch
                {
                    ToastSeverity.Success => (Brush)FindResource("SuccessBrush"),
                    ToastSeverity.Warning => (Brush)FindResource("WarningBrush"),
                    ToastSeverity.Error => (Brush)FindResource("ErrorBrush"),
                    _ => (Brush)FindResource("AccentBrush")
                }
            });
        }
    }

    private void OnToastCardLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not Border card || MotionBehavior.IsReducedMotion || !SystemParameters.ClientAreaAnimation)
            return;
        card.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)));
        var trnsfrm = new TranslateTransform();
        card.RenderTransform = trnsfrm;
        trnsfrm.BeginAnimation(TranslateTransform.XProperty,
            new DoubleAnimation(24, 0, TimeSpan.FromMilliseconds(260))
            { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
    }

    private void OnDismissClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is Guid id)
        {
            _notificationService?.Dismiss(id);
        }
    }
}
