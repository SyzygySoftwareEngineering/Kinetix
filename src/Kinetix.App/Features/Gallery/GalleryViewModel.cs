using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kinetix.App.ViewModels;
using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;

namespace Kinetix.App.Features.Gallery;

public partial class GalleryViewModel : ObservableObject
{
    private readonly IModCatalogService _catalogService;
    private readonly IInstalledModService _installedModService;
    private readonly IDownloadQueueService _downloadQueueService;
    private readonly IModRatingService _ratingService;
    private readonly ISessionService _sessionService;
    private readonly INavigationService _navigationService;
    private readonly INotificationService _notificationService;

    private string _searchQuery = string.Empty;
    private IReadOnlyDictionary<string, InstalledMod> _installedMap = new Dictionary<string, InstalledMod>();
    private IReadOnlyDictionary<string, ModRatingSummary> _ratingMap = new Dictionary<string, ModRatingSummary>();

    public event EventHandler<(ModCardItemViewModel Mod, Action OnConfirm)>? ConfirmUntrustedInstallRequested;
    public event EventHandler? FiltersChanged;

    [ObservableProperty]
    private ModCategory _selectedCategory = ModCategory.All;

    [ObservableProperty]
    private ModSortOption _selectedSort = ModSortOption.Recommended;

    [ObservableProperty]
    private ModTrustFilter _selectedTrustFilter = ModTrustFilter.All;

    [ObservableProperty]
    private ModInstallFilter _selectedInstallFilter = ModInstallFilter.All;

    public bool HasActiveSearchFilters =>
        SelectedCategory != ModCategory.All ||
        SelectedTrustFilter != ModTrustFilter.All ||
        SelectedInstallFilter != ModInstallFilter.All;

    public int ActiveSearchFilterCount =>
        (SelectedCategory != ModCategory.All ? 1 : 0) +
        (SelectedTrustFilter != ModTrustFilter.All ? 1 : 0) +
        (SelectedInstallFilter != ModInstallFilter.All ? 1 : 0);

    [ObservableProperty]
    private bool _hasNoResults;

    [ObservableProperty]
    private string _resultSummary = string.Empty;

    public ObservableCollection<ModCardItemViewModel> Mods { get; } = [];

    public IReadOnlyList<ModSortOption> SortOptions { get; } =
    [
        ModSortOption.Recommended,
        ModSortOption.RecentlyAdded,
        ModSortOption.NameAscending,
        ModSortOption.NameDescending
    ];

    public GalleryViewModel(
        IModCatalogService catalogService,
        IInstalledModService installedModService,
        IDownloadQueueService downloadQueueService,
        IModRatingService ratingService,
        ISessionService sessionService,
        INavigationService navigationService,
        INotificationService notificationService)
    {
        _catalogService = catalogService;
        _installedModService = installedModService;
        _downloadQueueService = downloadQueueService;
        _ratingService = ratingService;
        _sessionService = sessionService;
        _navigationService = navigationService;
        _notificationService = notificationService;

        _installedModService.InstalledModsChanged += (_, _) => System.Windows.Application.Current?.Dispatcher.InvokeAsync(RefreshAsync);
        _downloadQueueService.QueueChanged += (_, _) => System.Windows.Application.Current?.Dispatcher.InvokeAsync(SyncStates);
        _ratingService.RatingsChanged += (_, _) => System.Windows.Application.Current?.Dispatcher.InvokeAsync(RefreshAsync);
        _sessionService.SessionChanged += (_, _) => System.Windows.Application.Current?.Dispatcher.InvokeAsync(RefreshAsync);
    }

    public void ApplySearchQuery(string query)
    {
        _searchQuery = query ?? string.Empty;
        ApplyQuery();
    }

    public async Task RefreshAsync()
    {
        var installed = await _installedModService.GetInstalledModsAsync();
        _installedMap = installed.ToDictionary(x => x.ModId, StringComparer.OrdinalIgnoreCase);

        var session = _sessionService.CurrentSession;
        Guid? uid = session is null || session.IsGuest ? null : session.UserId;
        _ratingMap = await _ratingService.GetAllSummariesAsync(uid);

        ApplyQuery();
    }

    partial void OnSelectedCategoryChanged(ModCategory value)
    {
        NotifyFilterState();
        ApplyQuery();
    }

    partial void OnSelectedSortChanged(ModSortOption value) => ApplyQuery();

    partial void OnSelectedTrustFilterChanged(ModTrustFilter value)
    {
        NotifyFilterState();
        ApplyQuery();
    }

    partial void OnSelectedInstallFilterChanged(ModInstallFilter value)
    {
        NotifyFilterState();
        ApplyQuery();
    }

    private void NotifyFilterState()
    {
        OnPropertyChanged(nameof(HasActiveSearchFilters));
        OnPropertyChanged(nameof(ActiveSearchFilterCount));
        FiltersChanged?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void SelectCategory(ModCategory category) => SelectedCategory = category;

    [RelayCommand]
    public void ResetFilters()
    {
        SelectedCategory = ModCategory.All;
        SelectedTrustFilter = ModTrustFilter.All;
        SelectedInstallFilter = ModInstallFilter.All;
        SelectedSort = ModSortOption.Recommended;
        _searchQuery = string.Empty;
        NotifyFilterState();
        ApplyQuery();
    }

    [RelayCommand]
    private void OpenDetails(ModCardItemViewModel? item)
    {
        if (item is not null)
            _navigationService.NavigateToModDetail(item.Id, AppRoute.Gallery);
    }

    [RelayCommand]
    private async Task InstallOrCancelAsync(ModCardItemViewModel? item)
    {
        if (item is null) return;

        if (item.IsDownloadingOrQueued && item.ActiveDownloadTaskId is Guid taskId)
        {
            await _downloadQueueService.CancelDownloadAsync(taskId);
            return;
        }

        if (item.IsNotInstalled)
        {
            if (!item.IsTrustedByKinetix)
            {
                ConfirmUntrustedInstallRequested?.Invoke(this, (item, async () =>
                {
                    await _downloadQueueService.EnqueueInstallAsync(item.Definition);
                }));
                return;
            }

            await _downloadQueueService.EnqueueInstallAsync(item.Definition);
            return;
        }

        if (item.IsInstalled)
        {
            _navigationService.NavigateToModDetail(item.Id, AppRoute.Gallery);
        }
    }

    public async Task RateModAsync(ModCardItemViewModel? item, int stars)
    {
        if (item is null) return;
        var result = await _ratingService.SubmitRatingAsync(item.Id, stars);
        if (!result.Succeeded)
        {
            _notificationService.Show("Cannot rate mod", result.ErrorMessage ?? "Rating rejected.", ToastSeverity.Warning);
            return;
        }

        _notificationService.Show("Rating saved", $"Rated {item.Name} {stars}/5 stars.", ToastSeverity.Success);
    }

    private void ApplyQuery()
    {
        var results = _catalogService.QueryMods(_searchQuery, SelectedCategory, SelectedSort);
        Mods.Clear();

        var session = _sessionService.CurrentSession;
        bool isGuest = session is null || session.IsGuest;

        foreach (var def in results)
        {
            if (SelectedTrustFilter == ModTrustFilter.TrustedOnly && !def.IsTrustedByKinetix)
                continue;
            if (SelectedTrustFilter == ModTrustFilter.UnverifiedOnly && def.IsTrustedByKinetix)
                continue;

            bool isInstalled = _installedMap.ContainsKey(def.Id);
            if (SelectedInstallFilter == ModInstallFilter.InstalledOnly && !isInstalled)
                continue;
            if (SelectedInstallFilter == ModInstallFilter.NotInstalled && isInstalled)
                continue;

            var vm = new ModCardItemViewModel(def);
            _installedMap.TryGetValue(def.Id, out var inst);
            vm.SyncState(inst, _downloadQueueService.GetActiveOrLatestTaskForMod(def.Id));
            _ratingMap.TryGetValue(def.Id, out var rating);
            vm.SyncRating(rating, isGuest);
            Mods.Add(vm);
        }

        HasNoResults = Mods.Count == 0;
        ResultSummary = Mods.Count == 1
            ? "1 mod"
            : $"{Mods.Count} mods";
    }

    private void SyncStates()
    {
        var session = _sessionService.CurrentSession;
        bool isGuest = session is null || session.IsGuest;

        foreach (var vm in Mods)
        {
            _installedMap.TryGetValue(vm.Id, out var inst);
            vm.SyncState(inst, _downloadQueueService.GetActiveOrLatestTaskForMod(vm.Id));
            _ratingMap.TryGetValue(vm.Id, out var rating);
            vm.SyncRating(rating, isGuest);
        }
    }
}
