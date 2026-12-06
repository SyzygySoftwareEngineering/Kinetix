using System.Collections.ObjectModel;
using System.Windows;
using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;

namespace Kinetix.App.Services;

public sealed class NotificationService : INotificationService
{
    private const int MaxToasts = 3;
    private readonly List<ToastNotification> _active = [];
    private readonly object _sync = new();

    public IReadOnlyList<ToastNotification> ActiveToasts
    {
        get
        {
            lock (_sync)
            {
                return _active.ToList();
            }
        }
    }

    public event EventHandler? ToastsChanged;

    public void Show(string title, string message, ToastSeverity severity = ToastSeverity.Info)
    {
        var toast = new ToastNotification
        {
            Title = title,
            Message = message,
            Severity = severity
        };

        lock (_sync)
        {
            _active.Add(toast);
            while (_active.Count > MaxToasts)
            {
                _active.RemoveAt(0);
            }
        }

        ToastsChanged?.Invoke(this, EventArgs.Empty);

        _ = AutoDismissAsync(toast.Id);
    }

    public void Dismiss(Guid id)
    {
        bool removed;
        lock (_sync)
        {
            removed = _active.RemoveAll(t => t.Id == id) > 0;
        }

        if (removed)
        {
            ToastsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private async Task AutoDismissAsync(Guid id)
    {
        await Task.Delay(4000).ConfigureAwait(false);
        Dismiss(id);
    }
}

public sealed class NavigationService : INavigationService
{
    private AppRoute _previousNonDetailRoute = AppRoute.Gallery;

    public AppRoute CurrentRoute { get; private set; } = AppRoute.Overview;
    public string? CurrentModDetailId { get; private set; }

    public event EventHandler? NavigationChanged;

    public void NavigateTo(AppRoute route)
    {
        if (route != AppRoute.ModDetail)
        {
            _previousNonDetailRoute = route;
            CurrentModDetailId = null;
        }

        CurrentRoute = route;
        NavigationChanged?.Invoke(this, EventArgs.Empty);
    }

    public void NavigateToModDetail(string modId, AppRoute returnRoute = AppRoute.Gallery)
    {
        _previousNonDetailRoute = returnRoute == AppRoute.ModDetail ? AppRoute.Gallery : returnRoute;
        CurrentModDetailId = modId;
        CurrentRoute = AppRoute.ModDetail;
        NavigationChanged?.Invoke(this, EventArgs.Empty);
    }

    public void GoBack()
    {
        CurrentModDetailId = null;
        CurrentRoute = _previousNonDetailRoute;
        NavigationChanged?.Invoke(this, EventArgs.Empty);
    }
}

public sealed class MotionService : IMotionService
{
    private readonly ISettingsService _settingsService;

    public MotionService(ISettingsService settingsService)
    {
        _settingsService = settingsService;
        _settingsService.SettingsChanged += (_, _) => MotionPreferenceChanged?.Invoke(this, EventArgs.Empty);
    }

    public bool IsReducedMotionEnabled =>
        _settingsService.Current.ReduceMotion || !SystemParameters.ClientAreaAnimation;

    public event EventHandler? MotionPreferenceChanged;

    public TimeSpan ScaleDuration(TimeSpan normalDuration) =>
        IsReducedMotionEnabled ? TimeSpan.Zero : normalDuration;
}
