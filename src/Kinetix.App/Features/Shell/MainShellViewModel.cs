using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kinetix.App.Features.About;
using Kinetix.App.Features.Gallery;
using Kinetix.App.Features.InstalledMods;
using Kinetix.App.Features.Overview;
using Kinetix.App.Features.Settings;
using Kinetix.App.Features.Updates;
using Kinetix.App.ViewModels;
using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;

namespace Kinetix.App.Features.Shell;

public partial class MainShellViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IDownloadQueueService _downloadQueueService;
    private readonly IUpdateService _updateService;
    private readonly ISessionService _sessionService;
    private readonly IAuthService _authService;

    public OverviewViewModel OverviewVm { get; }
    public GalleryViewModel GalleryVm { get; }
    public ModDetailViewModel ModDetailVm { get; }
    public InstalledModsViewModel InstalledModsVm { get; }
    public UpdatesViewModel UpdatesVm { get; }
    public SettingsViewModel SettingsVm { get; }
    public AboutViewModel AboutVm { get; }

    public event EventHandler? SignedOut;
    public event EventHandler? FocusSearchRequested;
    public event EventHandler<DownloadTask?>? OpenDownloadQueueRequested;
    public event EventHandler? OpenAccountDialogRequested;
    public event EventHandler? StartSimulatedUpdateRestartRequested;

    [ObservableProperty]
    private AppRoute _currentRoute = AppRoute.Overview;

    [ObservableProperty]
    private object? _currentPageViewModel;

    [ObservableProperty]
    private string _globalSearchQuery = string.Empty;

    [ObservableProperty]
    private bool _isSearchFilterOpen;

    public IReadOnlyList<ModCategory> CategoryFilterOptions { get; } = Enum.GetValues<ModCategory>();
    public IReadOnlyList<ModTrustFilter> TrustFilterOptions { get; } = Enum.GetValues<ModTrustFilter>();
    public IReadOnlyList<ModInstallFilter> InstallFilterOptions { get; } = Enum.GetValues<ModInstallFilter>();

    public ModCategory SearchCategoryFilter
    {
        get => GalleryVm.SelectedCategory;
        set
        {
            if (GalleryVm.SelectedCategory != value)
            {
                GalleryVm.SelectedCategory = value;
                if (CurrentRoute != AppRoute.Gallery)
                    _navigationService.NavigateTo(AppRoute.Gallery);
            }
        }
    }

    public ModTrustFilter SearchTrustFilter
    {
        get => GalleryVm.SelectedTrustFilter;
        set
        {
            if (GalleryVm.SelectedTrustFilter != value)
            {
                GalleryVm.SelectedTrustFilter = value;
                if (CurrentRoute != AppRoute.Gallery)
                    _navigationService.NavigateTo(AppRoute.Gallery);
            }
        }
    }

    public ModInstallFilter SearchInstallFilter
    {
        get => GalleryVm.SelectedInstallFilter;
        set
        {
            if (GalleryVm.SelectedInstallFilter != value)
            {
                GalleryVm.SelectedInstallFilter = value;
                if (CurrentRoute != AppRoute.Gallery)
                    _navigationService.NavigateTo(AppRoute.Gallery);
            }
        }
    }

    public bool HasActiveSearchFilters => GalleryVm.HasActiveSearchFilters;
    public int ActiveSearchFilterCount => GalleryVm.ActiveSearchFilterCount;

    [ObservableProperty]
    private string _accountDisplayName = "Local User";

    [ObservableProperty]
    private string _accountEmail = string.Empty;

    [ObservableProperty]
    private bool _isGuestSession;

    public string AccountInitial => string.IsNullOrWhiteSpace(AccountDisplayName) ? "?" : AccountDisplayName[..1].ToUpperInvariant();
    public string AccountActionLabel => IsGuestSession ? "Sign In / Switch Account" : "Sign Out";
    public string AccountSessionNote => IsGuestSession
        ? "Guest session. Sign in to rate or report mods."
        : "Your profile and ratings are saved on this computer.";

    [ObservableProperty]
    private bool _hasActiveDownload;

    [ObservableProperty]
    private string _activeDownloadName = string.Empty;

    [ObservableProperty]
    private double _activeDownloadPercent;

    [ObservableProperty]
    private Guid? _activeDownloadTaskId;

    [ObservableProperty]
    private bool _showSidebarUpdateButton;

    [ObservableProperty]
    private bool _hasUpdateBadge;

    [ObservableProperty]
    private string _availableUpdateVersionLabel = string.Empty;

    public ObservableCollection<DownloadTask> QueueTasks { get; } = [];

    public MainShellViewModel(
        INavigationService navigationService,
        IDownloadQueueService downloadQueueService,
        IUpdateService updateService,
        ISessionService sessionService,
        IAuthService authService,
        OverviewViewModel overviewVm,
        GalleryViewModel galleryVm,
        ModDetailViewModel modDetailVm,
        InstalledModsViewModel installedModsVm,
        UpdatesViewModel updatesVm,
        SettingsViewModel settingsVm,
        AboutViewModel aboutVm)
    {
        _navigationService = navigationService;
        _downloadQueueService = downloadQueueService;
        _updateService = updateService;
        _sessionService = sessionService;
        _authService = authService;

        OverviewVm = overviewVm;
        GalleryVm = galleryVm;
        ModDetailVm = modDetailVm;
        InstalledModsVm = installedModsVm;
        UpdatesVm = updatesVm;
        SettingsVm = settingsVm;
        AboutVm = aboutVm;

        _navigationService.NavigationChanged += (_, _) => SyncNavigation();
        _downloadQueueService.QueueChanged += (_, _) => System.Windows.Application.Current?.Dispatcher.InvokeAsync(RefreshFooterState);
        _updateService.UpdateInfoChanged += (_, _) => System.Windows.Application.Current?.Dispatcher.InvokeAsync(RefreshFooterState);
        _sessionService.SessionChanged += (_, s) => System.Windows.Application.Current?.Dispatcher.InvokeAsync(() => SyncSession(s));
        UpdatesVm.UpdateRestartRequested += (_, _) => StartSimulatedUpdateRestartRequested?.Invoke(this, EventArgs.Empty);
        GalleryVm.FiltersChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(SearchCategoryFilter));
            OnPropertyChanged(nameof(SearchTrustFilter));
            OnPropertyChanged(nameof(SearchInstallFilter));
            OnPropertyChanged(nameof(HasActiveSearchFilters));
            OnPropertyChanged(nameof(ActiveSearchFilterCount));
        };

        SyncSession(_sessionService.CurrentSession);
        SyncNavigation();
        RefreshFooterState();
    }

    public async Task ActivateShellAsync()
    {
        SyncSession(_sessionService.CurrentSession);
        await OverviewVm.ActivateAsync();
        await GalleryVm.RefreshAsync();
        await InstalledModsVm.RefreshAsync();
        await SettingsVm.LoadAsync();
        UpdatesVm.RefreshFromService();
        RefreshFooterState();
    }

    partial void OnGlobalSearchQueryChanged(string value)
    {
        GalleryVm.ApplySearchQuery(value);
        InstalledModsVm.ApplySearchQuery(value);

        if (!string.IsNullOrWhiteSpace(value) &&
            CurrentRoute != AppRoute.Gallery &&
            CurrentRoute != AppRoute.InstalledMods)
        {
            _navigationService.NavigateTo(AppRoute.Gallery);
        }
    }

    [RelayCommand]
    private void Navigate(AppRoute route) => _navigationService.NavigateTo(route);

    [RelayCommand]
    private void ClearSearch() => GlobalSearchQuery = string.Empty;

    [RelayCommand]
    private void ToggleSearchFilter() => IsSearchFilterOpen = !IsSearchFilterOpen;

    [RelayCommand]
    private void CloseSearchFilter() => IsSearchFilterOpen = false;

    [RelayCommand]
    private void ResetSearchFilters()
    {
        GlobalSearchQuery = string.Empty;
        GalleryVm.ResetFilters();
    }

    [RelayCommand]
    private void RequestFocusSearch() => FocusSearchRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private async Task CancelActiveDownloadAsync()
    {
        if (ActiveDownloadTaskId is Guid id)
        {
            await _downloadQueueService.CancelDownloadAsync(id);
        }
    }

    [RelayCommand]
    private void OpenDownloadQueue() => OpenDownloadQueueRequested?.Invoke(this, null);

    [RelayCommand]
    private void OpenAccountDialog() => OpenAccountDialogRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private async Task TriggerSidebarUpdateAsync()
    {
        _navigationService.NavigateTo(AppRoute.Updates);
        await UpdatesVm.StartUpdateFlowCommand.ExecuteAsync(null);
    }

    [RelayCommand]
    public async Task SignOutAsync()
    {
        OverviewVm.Deactivate();
        await _authService.SignOutAsync();
        SignedOut?.Invoke(this, EventArgs.Empty);
    }

    private int navigationVersion;
    [ObservableProperty] private bool _isPageLoading;
    [ObservableProperty] private string _pageLoadError = string.Empty;

    private async void SyncNavigation()
    {
        var version = ++navigationVersion;
        IsPageLoading = true;
        PageLoadError = string.Empty;
        CurrentRoute = _navigationService.CurrentRoute;

        OverviewVm.Deactivate();

        if (CurrentRoute == AppRoute.ModDetail && !string.IsNullOrEmpty(_navigationService.CurrentModDetailId))
        {
            ModDetailVm.LoadMod(_navigationService.CurrentModDetailId);
        }

        if (CurrentRoute == AppRoute.Updates)
        {
            UpdatesVm.RefreshFromService();
        }

        CurrentPageViewModel = CurrentRoute switch
        {
            AppRoute.Overview => OverviewVm,
            AppRoute.Gallery => GalleryVm,
            AppRoute.ModDetail => ModDetailVm,
            AppRoute.InstalledMods => InstalledModsVm,
            AppRoute.Updates => UpdatesVm,
            AppRoute.Settings => SettingsVm,
            AppRoute.About => AboutVm,
            _ => OverviewVm
        };
        try
        {
            await Task.Yield();
            switch (CurrentRoute)
            {
                case AppRoute.Overview: await OverviewVm.ActivateAsync(); break;
                case AppRoute.Gallery: await GalleryVm.RefreshAsync(); break;
                case AppRoute.InstalledMods: await InstalledModsVm.RefreshAsync(); break;
                case AppRoute.Settings: await SettingsVm.LoadAsync(); break;
            }
        }
        catch (Exception)
        {
            if (version == navigationVersion) PageLoadError = "This page could not refresh. Open it again to retry.";
        }
        finally
        {
            if (version == navigationVersion) IsPageLoading = false;
        }
    }

    private void RefreshFooterState()
    {
        var tasks = _downloadQueueService.GetTasks();
        QueueTasks.Clear();
        foreach (var t in tasks)
            QueueTasks.Add(t);

        var active = tasks.FirstOrDefault(t => t.Status == DownloadStatus.Downloading)
                     ?? tasks.FirstOrDefault(t => t.Status == DownloadStatus.Queued);

        if (active is not null)
        {
            HasActiveDownload = true;
            ActiveDownloadTaskId = active.TaskId;
            ActiveDownloadName = active.ModName;
            ActiveDownloadPercent = active.ProgressPercent;
            ShowSidebarUpdateButton = false;
        }
        else
        {
            HasActiveDownload = false;
            ActiveDownloadTaskId = null;
            ActiveDownloadName = string.Empty;
            ActiveDownloadPercent = 0;
            ShowSidebarUpdateButton = _updateService.IsUpdateAvailable;
        }

        HasUpdateBadge = _updateService.IsUpdateAvailable;
        AvailableUpdateVersionLabel = _updateService.IsUpdateAvailable
            ? $"Update {_updateService.CurrentUpdate.AvailableVersion}"
            : string.Empty;
    }

    private void SyncSession(UserSession? session)
    {
        if (session is null)
        {
            AccountDisplayName = "Signed out";
            AccountEmail = string.Empty;
            IsGuestSession = false;
        }
        else
        {
            AccountDisplayName = session.DisplayName;
            AccountEmail = session.Email;
            IsGuestSession = session.IsGuest;
        }
        OnPropertyChanged(nameof(AccountInitial));
        OnPropertyChanged(nameof(AccountActionLabel));
        OnPropertyChanged(nameof(AccountSessionNote));
    }
}
