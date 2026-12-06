using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kinetix.App.ViewModels;
using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;

namespace Kinetix.App.Features.InstalledMods;

public enum InstalledFilterOption
{
    All,
    Enabled,
    Disabled,
    Downloading
}

public partial class InstalledModsViewModel : ObservableObject
{
    private readonly IModCatalogService _catalogService;
    private readonly IInstalledModService _installedModService;
    private readonly IDownloadQueueService _downloadQueueService;
    private readonly INavigationService _navigationService;
    private readonly ISettingsService _settingsService;
    private readonly INotificationService _notificationService;

    private string _searchQuery = string.Empty;

    public event EventHandler<(ModCardItemViewModel Mod, Action OnConfirm)>? ConfirmRemovalRequested;
    public event EventHandler<ModCardItemViewModel>? OpenConfigRequested;

    [ObservableProperty]
    private InstalledFilterOption _selectedFilter = InstalledFilterOption.All;

    [ObservableProperty]
    private bool _isEmpty;

    [ObservableProperty]
    private string _countSummary = "0 simulated mods";

    public ObservableCollection<ModCardItemViewModel> Items { get; } = [];

    public InstalledModsViewModel(
        IModCatalogService catalogService,
        IInstalledModService installedModService,
        IDownloadQueueService downloadQueueService,
        INavigationService navigationService,
        ISettingsService settingsService,
        INotificationService notificationService)
    {
        _catalogService = catalogService;
        _installedModService = installedModService;
        _downloadQueueService = downloadQueueService;
        _navigationService = navigationService;
        _settingsService = settingsService;
        _notificationService = notificationService;

        _installedModService.InstalledModsChanged += (_, _) => System.Windows.Application.Current?.Dispatcher.InvokeAsync(RefreshAsync);
        _downloadQueueService.QueueChanged += (_, _) => System.Windows.Application.Current?.Dispatcher.InvokeAsync(RefreshAsync);
    }

    public void ApplySearchQuery(string query)
    {
        _searchQuery = query ?? string.Empty;
        _ = RefreshAsync();
    }

    partial void OnSelectedFilterChanged(InstalledFilterOption value) => _ = RefreshAsync();

    public async Task RefreshAsync()
    {
        var installed = await _installedModService.GetInstalledModsAsync();
        var installedMap = installed.ToDictionary(x => x.ModId, StringComparer.OrdinalIgnoreCase);

        var activeTasks = _downloadQueueService.GetTasks()
            .Where(t => t.Status is DownloadStatus.Queued or DownloadStatus.Downloading)
            .ToDictionary(t => t.ModId, StringComparer.OrdinalIgnoreCase);

        var allModIds = installedMap.Keys.Union(activeTasks.Keys, StringComparer.OrdinalIgnoreCase);

        var list = new List<ModCardItemViewModel>();
        foreach (var modId in allModIds)
        {
            var def = _catalogService.GetById(modId);
            if (def is null) continue;

            if (!string.IsNullOrWhiteSpace(_searchQuery))
            {
                var term = _searchQuery.Trim();
                bool matches = def.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                               def.Category.ToString().Contains(term, StringComparison.OrdinalIgnoreCase) ||
                               def.ShortDescription.Contains(term, StringComparison.OrdinalIgnoreCase);
                if (!matches) continue;
            }

            var vm = new ModCardItemViewModel(def);
            installedMap.TryGetValue(modId, out var inst);
            activeTasks.TryGetValue(modId, out var task);
            vm.SyncState(inst, task);

            bool passFilter = SelectedFilter switch
            {
                InstalledFilterOption.Enabled => vm.InstallState == ModInstallState.InstalledEnabled,
                InstalledFilterOption.Disabled => vm.InstallState == ModInstallState.InstalledDisabled,
                InstalledFilterOption.Downloading => vm.IsDownloadingOrQueued,
                _ => true
            };

            if (passFilter)
                list.Add(vm);
        }

        Items.Clear();
        foreach (var item in list.OrderByDescending(x => x.IsDownloadingOrQueued).ThenBy(x => x.Name))
            Items.Add(item);

        IsEmpty = Items.Count == 0;
        CountSummary = Items.Count == 1
            ? "1 installed mod"
            : $"{Items.Count} installed mods";
    }

    [RelayCommand]
    private void SelectFilter(InstalledFilterOption filter) => SelectedFilter = filter;

    [RelayCommand]
    private void BrowseGallery() => _navigationService.NavigateTo(AppRoute.Gallery);

    [RelayCommand]
    private void OpenDetails(ModCardItemViewModel? item)
    {
        if (item is not null)
            _navigationService.NavigateToModDetail(item.Id, AppRoute.InstalledMods);
    }

    [RelayCommand]
    private async Task ToggleEnabledAsync(ModCardItemViewModel? item)
    {
        if (item is null || !item.IsInstalled) return;
        await _installedModService.SetEnabledAsync(item.Id, item.IsEnabled);
        _notificationService.Show(
            item.IsEnabled ? "Mod enabled" : "Mod disabled",
            item.IsEnabled ? $"{item.Name} is now active on Windows." : $"{item.Name} reverted to Windows default.",
            ToastSeverity.Info);
    }

    [RelayCommand]
    private void ConfigureMod(ModCardItemViewModel? item)
    {
        if (item is not null && item.IsInstalled)
            OpenConfigRequested?.Invoke(this, item);
    }

    [RelayCommand]
    private async Task CancelDownloadAsync(ModCardItemViewModel? item)
    {
        if (item?.ActiveDownloadTaskId is Guid id)
            await _downloadQueueService.CancelDownloadAsync(id);
    }

    [RelayCommand]
    private void RemoveMod(ModCardItemViewModel? item)
    {
        if (item is null || !item.IsInstalled) return;

        async void ExecuteRemoval()
        {
            await _installedModService.RemoveModAsync(item.Id);
            _notificationService.Show("Mod removed (simulation)", $"{item.Name} removed from Installed Mods.", ToastSeverity.Info);
        }

        if (_settingsService.Current.ConfirmBeforeModRemoval)
            ConfirmRemovalRequested?.Invoke(this, (item, ExecuteRemoval));
        else
            ExecuteRemoval();
    }
}
