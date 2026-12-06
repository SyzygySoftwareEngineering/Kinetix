using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kinetix.App.ViewModels;
using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;

namespace Kinetix.App.Features.Overview;

public partial class OverviewViewModel : ObservableObject
{
    private readonly ISystemInfoService _systemInfoService;
    private readonly IModCatalogService _catalogService;
    private readonly IInstalledModService _installedModService;
    private readonly IDownloadQueueService _downloadQueueService;
    private readonly IUpdateService _updateService;
    private readonly INavigationService _navigationService;
    private readonly DispatcherTimer _refreshTimer;

    public event EventHandler<ModCardItemViewModel>? OpenConfigRequested;

    [ObservableProperty]
    private string _osHeaderBadge = "Reading Windows info...";

    [ObservableProperty]
    private string _cpuName = "Reading...";

    [ObservableProperty]
    private string _cpuUsageDisplay = "Unavailable";

    [ObservableProperty]
    private double _cpuUsageValue;

    [ObservableProperty]
    private string _ramMainDisplay = "Reading...";

    [ObservableProperty]
    private string _ramSubDisplay = "Unavailable";

    [ObservableProperty]
    private double _ramUsageValue;

    [ObservableProperty]
    private string _storageMainDisplay = "Reading...";

    [ObservableProperty]
    private string _storageSubDisplay = "Unavailable";

    [ObservableProperty]
    private double _storageUsageValue;

    [ObservableProperty]
    private string _gpuName = "Reading...";

    [ObservableProperty]
    private bool _hasAvailableUpdate;

    [ObservableProperty]
    private string _updateNoticeText = string.Empty;

    [ObservableProperty]
    private bool _hasInstalledMods;

    public ObservableCollection<ModCardItemViewModel> YourMods { get; } = [];
    public ObservableCollection<ModCardItemViewModel> RecentlyAddedMods { get; } = [];

    public OverviewViewModel(
        ISystemInfoService systemInfoService,
        IModCatalogService catalogService,
        IInstalledModService installedModService,
        IDownloadQueueService downloadQueueService,
        IUpdateService updateService,
        INavigationService navigationService)
    {
        _systemInfoService = systemInfoService;
        _catalogService = catalogService;
        _installedModService = installedModService;
        _downloadQueueService = downloadQueueService;
        _updateService = updateService;
        _navigationService = navigationService;

        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.5) };
        _refreshTimer.Tick += async (_, _) => await RefreshSystemInfoAsync();

        _installedModService.InstalledModsChanged += (_, _) => System.Windows.Application.Current?.Dispatcher.InvokeAsync(RefreshModsAsync);
        _downloadQueueService.QueueChanged += (_, _) => System.Windows.Application.Current?.Dispatcher.InvokeAsync(SyncDownloadStates);
        _updateService.UpdateInfoChanged += (_, _) => System.Windows.Application.Current?.Dispatcher.InvokeAsync(RefreshUpdateNotice);
    }

    public async Task ActivateAsync()
    {
        await RefreshSystemInfoAsync();
        await RefreshModsAsync();
        RefreshUpdateNotice();
        if (!_refreshTimer.IsEnabled)
            _refreshTimer.Start();
    }

    public void Deactivate()
    {
        if (_refreshTimer.IsEnabled)
            _refreshTimer.Stop();
    }

    [RelayCommand]
    private void OpenGallery() => _navigationService.NavigateTo(AppRoute.Gallery);

    [RelayCommand]
    private void OpenInstalledMods() => _navigationService.NavigateTo(AppRoute.InstalledMods);

    [RelayCommand]
    private void OpenUpdates() => _navigationService.NavigateTo(AppRoute.Updates);

    [RelayCommand]
    private void OpenModDetail(ModCardItemViewModel? item)
    {
        if (item is not null)
            _navigationService.NavigateToModDetail(item.Id, AppRoute.Overview);
    }

    [RelayCommand]
    private void ConfigureMod(ModCardItemViewModel? item)
    {
        if (item is not null && item.IsInstalled)
            OpenConfigRequested?.Invoke(this, item);
    }

    private async Task RefreshSystemInfoAsync()
    {
        var snap = await _systemInfoService.GetSnapshotAsync();
        OsHeaderBadge = $"{snap.OsName} · {snap.OsEdition} · {snap.OsBuild}";
        CpuName = snap.CpuName;
        CpuUsageValue = snap.CpuUsagePercent ?? 0;
        CpuUsageDisplay = snap.CpuUsagePercent.HasValue ? $"{snap.CpuUsagePercent.Value:F1}% usage" : "Unavailable";

        if (snap.RamTotalGb.HasValue && snap.RamUsedGb.HasValue && snap.RamUsagePercent.HasValue)
        {
            RamMainDisplay = $"{snap.RamUsedGb.Value:F1} / {snap.RamTotalGb.Value:F0} GB";
            RamSubDisplay = $"{snap.RamUsagePercent.Value:F0}% usage";
            RamUsageValue = snap.RamUsagePercent.Value;
        }
        else
        {
            RamMainDisplay = "Unavailable";
            RamSubDisplay = "Unavailable";
            RamUsageValue = 0;
        }

        if (!string.Equals(snap.StorageSummary, "Unavailable", StringComparison.OrdinalIgnoreCase))
        {
            int idx = snap.StorageSummary.IndexOf(" of ", StringComparison.OrdinalIgnoreCase);
            if (idx > 0)
            {
                StorageMainDisplay = snap.StorageSummary[..idx];
                StorageSubDisplay = snap.StorageSummary[(idx + 1)..];
            }
            else
            {
                StorageMainDisplay = snap.StorageSummary;
                StorageSubDisplay = "System drive";
            }
        }
        else
        {
            StorageMainDisplay = "Unavailable";
            StorageSubDisplay = "System drive";
        }
        StorageUsageValue = snap.StorageUsedPercent ?? 0;
        GpuName = snap.GpuName;
    }

    private async Task RefreshModsAsync()
    {
        var installed = await _installedModService.GetInstalledModsAsync();
        var installedMap = installed.ToDictionary(x => x.ModId, StringComparer.OrdinalIgnoreCase);

        YourMods.Clear();
        foreach (var inst in installed.Take(4))
        {
            var def = _catalogService.GetById(inst.ModId);
            if (def is null) continue;
            var vm = new ModCardItemViewModel(def);
            vm.SyncState(inst, _downloadQueueService.GetActiveOrLatestTaskForMod(def.Id));
            YourMods.Add(vm);
        }
        HasInstalledMods = YourMods.Count > 0;

        RecentlyAddedMods.Clear();
        foreach (var mod in _catalogService.QueryMods(null, ModCategory.All, ModSortOption.RecentlyAdded).Take(4))
        {
            var vm = new ModCardItemViewModel(mod);
            installedMap.TryGetValue(mod.Id, out var inst);
            vm.SyncState(inst, _downloadQueueService.GetActiveOrLatestTaskForMod(mod.Id));
            RecentlyAddedMods.Add(vm);
        }
    }

    private void SyncDownloadStates()
    {
        foreach (var vm in YourMods.Concat(RecentlyAddedMods))
        {
            var task = _downloadQueueService.GetActiveOrLatestTaskForMod(vm.Id);
            if (task is not null && task.Status is DownloadStatus.Queued or DownloadStatus.Downloading)
            {
                vm.SyncState(null, task);
            }
        }
    }

    private void RefreshUpdateNotice()
    {
        HasAvailableUpdate = _updateService.IsUpdateAvailable;
        UpdateNoticeText = HasAvailableUpdate
            ? $"Simulated update {_updateService.CurrentUpdate.AvailableVersion} is available."
            : string.Empty;
    }
}
