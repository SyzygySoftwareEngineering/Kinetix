using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kinetix.App.ViewModels;
using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;

namespace Kinetix.App.Features.Gallery;

public partial class ModDetailViewModel : ObservableObject
{
    private readonly IModCatalogService _catalogService;
    private readonly IInstalledModService _installedModService;
    private readonly IDownloadQueueService _downloadQueueService;
    private readonly IModRatingService _ratingService;
    private readonly ISessionService _sessionService;
    private readonly INavigationService _navigationService;
    private readonly ISettingsService _settingsService;
    private readonly INotificationService _notificationService;

    public event EventHandler<(ModCardItemViewModel Mod, Action OnConfirm)>? ConfirmRemovalRequested;
    public event EventHandler<(ModCardItemViewModel Mod, Action OnConfirm)>? ConfirmUntrustedInstallRequested;
    public event EventHandler<ModCardItemViewModel>? OpenConfigRequested;
    public event EventHandler<ModCardItemViewModel>? ReportModRequested;

    [ObservableProperty]
    private ModCardItemViewModel? _mod;

    public ModDetailViewModel(
        IModCatalogService catalogService,
        IInstalledModService installedModService,
        IDownloadQueueService downloadQueueService,
        IModRatingService ratingService,
        ISessionService sessionService,
        INavigationService navigationService,
        ISettingsService settingsService,
        INotificationService notificationService)
    {
        _catalogService = catalogService;
        _installedModService = installedModService;
        _downloadQueueService = downloadQueueService;
        _ratingService = ratingService;
        _sessionService = sessionService;
        _navigationService = navigationService;
        _settingsService = settingsService;
        _notificationService = notificationService;

        _installedModService.InstalledModsChanged += (_, _) => System.Windows.Application.Current?.Dispatcher.InvokeAsync(RefreshCurrentAsync);
        _downloadQueueService.QueueChanged += (_, _) => System.Windows.Application.Current?.Dispatcher.InvokeAsync(RefreshCurrentAsync);
        _ratingService.RatingsChanged += (_, _) => System.Windows.Application.Current?.Dispatcher.InvokeAsync(RefreshCurrentAsync);
        _sessionService.SessionChanged += (_, _) => System.Windows.Application.Current?.Dispatcher.InvokeAsync(RefreshCurrentAsync);
    }

    public void LoadMod(string modId)
    {
        var def = _catalogService.GetById(modId);
        if (def is null)
        {
            Mod = null;
            return;
        }

        Mod = new ModCardItemViewModel(def);
        _ = RefreshCurrentAsync();
    }

    private async Task RefreshCurrentAsync()
    {
        if (Mod is null) return;
        var inst = await _installedModService.GetByModIdAsync(Mod.Id);
        var task = _downloadQueueService.GetActiveOrLatestTaskForMod(Mod.Id);
        Mod.SyncState(inst, task);

        var session = _sessionService.CurrentSession;
        bool isGuest = session is null || session.IsGuest;
        Guid? uid = isGuest ? null : session!.UserId;
        var summary = await _ratingService.GetSummaryAsync(Mod.Id, uid);
        Mod.SyncRating(summary, isGuest);
    }

    [RelayCommand]
    private void GoBack() => _navigationService.GoBack();

    [RelayCommand]
    private async Task InstallAsync()
    {
        if (Mod is null || !Mod.IsNotInstalled) return;

        if (!Mod.IsTrustedByKinetix)
        {
            var target = Mod;
            ConfirmUntrustedInstallRequested?.Invoke(this, (target, async () =>
            {
                await _downloadQueueService.EnqueueInstallAsync(target.Definition);
            }));
            return;
        }

        await _downloadQueueService.EnqueueInstallAsync(Mod.Definition);
    }

    [RelayCommand]
    private async Task CancelDownloadAsync()
    {
        if (Mod?.ActiveDownloadTaskId is Guid id)
            await _downloadQueueService.CancelDownloadAsync(id);
    }

    [RelayCommand]
    private async Task ToggleEnabledAsync()
    {
        if (Mod is null || !Mod.IsInstalled) return;
        bool target = !Mod.IsEnabled;
        await _installedModService.SetEnabledAsync(Mod.Id, target);
        _notificationService.Show(
            target ? "Mod enabled" : "Mod disabled",
            target ? $"{Mod.Name} is now active on Windows." : $"{Mod.Name} reverted to Windows default.",
            ToastSeverity.Info);
    }

    [RelayCommand]
    private void Configure()
    {
        if (Mod is not null && Mod.IsInstalled)
            OpenConfigRequested?.Invoke(this, Mod);
    }

    [RelayCommand]
    private void ReportMod()
    {
        if (Mod is not null)
            ReportModRequested?.Invoke(this, Mod);
    }

    [RelayCommand]
    private async Task RateAsync(string? starsStr)
    {
        if (Mod is null || !int.TryParse(starsStr, out int stars))
            return;

        var result = await _ratingService.SubmitRatingAsync(Mod.Id, stars);
        if (!result.Succeeded)
        {
            _notificationService.Show("Cannot rate mod", result.ErrorMessage ?? "Rating rejected.", ToastSeverity.Warning);
            return;
        }

        _notificationService.Show("Rating saved", $"Rated {Mod.Name} {stars}/5 stars.", ToastSeverity.Success);
    }

    [RelayCommand]
    private void Remove()
    {
        if (Mod is null || !Mod.IsInstalled) return;

        var target = Mod;
        async void ExecuteRemoval()
        {
            await _installedModService.RemoveModAsync(target.Id);
            _notificationService.Show("Mod removed (simulation)", $"{target.Name} removed from Installed Mods.", ToastSeverity.Info);
        }

        if (_settingsService.Current.ConfirmBeforeModRemoval)
        {
            ConfirmRemovalRequested?.Invoke(this, (target, ExecuteRemoval));
        }
        else
        {
            ExecuteRemoval();
        }
    }
}
