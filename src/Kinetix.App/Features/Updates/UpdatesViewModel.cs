using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;

namespace Kinetix.App.Features.Updates;

public partial class UpdatesViewModel : ObservableObject
{
    private readonly IUpdateService _updateService;
    private readonly ISettingsService _settingsService;
    private readonly INotificationService _notificationService;

    public event EventHandler? UpdateRestartRequested;

    [ObservableProperty]
    private string _currentVersion = "0.1.0";

    [ObservableProperty]
    private string _availableVersion = "0.1.0";

    [ObservableProperty]
    private string _channel = "Local Dev · Mock Provider";

    [ObservableProperty]
    private UpdateState _state = UpdateState.Idle;

    [ObservableProperty]
    private string _statusMessage = "No update check run yet.";

    [ObservableProperty]
    private string _releaseNotes = string.Empty;

    [ObservableProperty]
    private string _checksumStatus = "Not verified";

    [ObservableProperty]
    private bool _isUpdateAvailable;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private double _downloadProgress;

    [ObservableProperty]
    private bool _mockUpdateEnabled;

    public UpdatesViewModel(
        IUpdateService updateService,
        ISettingsService settingsService,
        INotificationService notificationService)
    {
        _updateService = updateService;
        _settingsService = settingsService;
        _notificationService = notificationService;

        _updateService.UpdateInfoChanged += (_, info) =>
            System.Windows.Application.Current?.Dispatcher.InvokeAsync(() => ApplyUpdateInfo(info));

        RefreshFromService();
    }

    public void RefreshFromService()
    {
        MockUpdateEnabled = _settingsService.Current.MockUpdateAvailableForDev;
        ApplyUpdateInfo(_updateService.CurrentUpdate);
    }

    partial void OnMockUpdateEnabledChanged(bool value)
    {
        if (_settingsService.Current.MockUpdateAvailableForDev != value)
        {
            _updateService.SetMockUpdateAvailable(value);
        }
    }

    [RelayCommand]
    private async Task CheckForUpdatesAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var info = await _updateService.CheckForUpdatesAsync();
            ApplyUpdateInfo(info);
            if (_updateService.IsUpdateAvailable)
                _notificationService.Show("Update available (demo)", $"Simulated version {info.AvailableVersion} is ready.", ToastSeverity.Info);
            else
                _notificationService.Show("Update check", info.StatusMessage ?? "Check finished.", ToastSeverity.Info);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task StartUpdateFlowAsync()
    {
        if (IsBusy || !_updateService.IsUpdateAvailable)
            return;

        IsBusy = true;
        DownloadProgress = 0;

        try
        {
            var progress = new Progress<double>(p => DownloadProgress = p * 100.0);
            bool verified = await _updateService.DownloadAndVerifyUpdateAsync(progress);
            if (verified)
            {
                UpdateRestartRequested?.Invoke(this, EventArgs.Empty);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ApplyUpdateInfo(UpdateInfo info)
    {
        CurrentVersion = info.CurrentVersion;
        AvailableVersion = info.AvailableVersion;
        Channel = info.Channel;
        State = info.State;
        StatusMessage = info.StatusMessage ?? info.State.ToString();
        ReleaseNotes = info.ReleaseNotes;
        IsUpdateAvailable = _updateService.IsUpdateAvailable;
        ChecksumStatus = info.IsChecksumVerified && !string.IsNullOrEmpty(info.VerifiedSha256)
            ? $"Verified SHA-256: {info.VerifiedSha256[..16]}..."
            : (string.IsNullOrEmpty(info.ExpectedSha256) ? "No package queued" : $"Expected SHA-256: {info.ExpectedSha256[..16]}...");
    }
}

public partial class UpdateRestartViewModel(IUpdateService updateService) : ObservableObject
{
    [ObservableProperty]
    private double _progressFraction;

    [ObservableProperty]
    private string _statusText = "Applying simulated update...";

    public async Task RunSimulatedRestartAsync(CancellationToken cancellationToken = default)
    {
        ProgressFraction = 0.05;
        StatusText = "Verifying simulated package checksum...";
        await Task.Delay(250, cancellationToken);

        StatusText = "Applying simulated update...";
        var progress = new Progress<double>(p => ProgressFraction = p);
        await updateService.ApplySimulatedUpdateAsync(progress, cancellationToken);

        StatusText = "Simulated update complete. Returning to Kinetix...";
        ProgressFraction = 1.0;
        await Task.Delay(300, cancellationToken);
    }
}
