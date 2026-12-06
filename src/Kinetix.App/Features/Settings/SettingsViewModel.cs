using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kinetix.App.Helpers;
using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;
using Kinetix.Core.Validation;

namespace Kinetix.App.Features.Settings;

public partial class SettingsViewModel : ObservableObject
{
    private readonly ISettingsService _settingsService;
    private readonly IDownloadQueueService _downloadQueueService;
    private readonly ISessionService _sessionService;
    private readonly INotificationService _notificationService;

    private bool _isLoading;

    public event EventHandler<Action>? ConfirmResetRequested;
    public event EventHandler? SignOutRequested;

    [ObservableProperty]
    private bool _launchOnStartup;

    [ObservableProperty]
    private bool _confirmBeforeModRemoval = true;

    [ObservableProperty]
    private bool _autoCheckUpdates = true;

    [ObservableProperty]
    private string _downloadDirectory = string.Empty;

    [ObservableProperty]
    private int _maxConcurrentDownloads = 2;

    [ObservableProperty]
    private bool _compactMode;

    [ObservableProperty]
    private bool _reduceMotion;

    [ObservableProperty]
    private string _accountName = string.Empty;

    [ObservableProperty]
    private string _accountEmail = string.Empty;

    [ObservableProperty]
    private string? _pathValidationError;

    public IReadOnlyList<int> ConcurrentDownloadOptions { get; } = [1, 2, 3, 4];

    public SettingsViewModel(
        ISettingsService settingsService,
        IDownloadQueueService downloadQueueService,
        ISessionService sessionService,
        INotificationService notificationService)
    {
        _settingsService = settingsService;
        _downloadQueueService = downloadQueueService;
        _sessionService = sessionService;
        _notificationService = notificationService;

        _sessionService.SessionChanged += (_, s) => System.Windows.Application.Current?.Dispatcher.InvokeAsync(() => SyncAccount(s));
    }

    public async Task LoadAsync()
    {
        _isLoading = true;
        try
        {
            var s = await _settingsService.LoadAsync();
            LaunchOnStartup = s.LaunchOnStartup;
            ConfirmBeforeModRemoval = s.ConfirmBeforeModRemoval;
            AutoCheckUpdates = s.AutoCheckUpdates;
            DownloadDirectory = s.DownloadDirectory;
            MaxConcurrentDownloads = s.MaxConcurrentDownloads;
            CompactMode = s.CompactMode;
            ReduceMotion = s.ReduceMotion;
            PathValidationError = null;
            SyncAccount(_sessionService.CurrentSession);
        }
        finally
        {
            _isLoading = false;
        }
    }

    partial void OnLaunchOnStartupChanged(bool value) => _ = PersistCurrentAsync();
    partial void OnConfirmBeforeModRemovalChanged(bool value) => _ = PersistCurrentAsync();
    partial void OnAutoCheckUpdatesChanged(bool value) => _ = PersistCurrentAsync();
    partial void OnMaxConcurrentDownloadsChanged(int value) => _ = PersistCurrentAsync();
    partial void OnCompactModeChanged(bool value) => _ = PersistCurrentAsync();

    partial void OnReduceMotionChanged(bool value)
    {
        MotionBehavior.IsReducedMotion = value;
        _ = PersistCurrentAsync();
    }

    partial void OnDownloadDirectoryChanged(string value)
    {
        if (!PathValidator.TryValidateLocalDirectoryPath(value, out var error))
        {
            PathValidationError = error;
            return;
        }
        PathValidationError = null;
        _ = PersistCurrentAsync();
    }

    [RelayCommand]
    private void BrowseDownloadDirectory()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "Select simulated download folder",
            InitialDirectory = Directory.Exists(DownloadDirectory) ? DownloadDirectory : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
        };

        if (dialog.ShowDialog() == true)
        {
            DownloadDirectory = dialog.FolderName;
        }
    }

    [RelayCommand]
    private async Task ClearCompletedDownloadsAsync()
    {
        await _downloadQueueService.ClearCompletedAsync();
        _notificationService.Show("Queue cleared", "Completed and cancelled items cleared from the queue.", ToastSeverity.Info);
    }

    [RelayCommand]
    private void OpenLogsFolder()
    {
        var path = _settingsService.GetLogsDirectoryPath();
        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = path,
            UseShellExecute = true
        });
    }

    [RelayCommand]
    private async Task ExportDiagnosticsAsync()
    {
        var filePath = await _settingsService.ExportSanitizedDiagnosticsAsync();
        _notificationService.Show("Diagnostics exported", $"Saved sanitized report to {Path.GetFileName(filePath)}.", ToastSeverity.Success);
    }

    [RelayCommand]
    private void ResetPreferences()
    {
        ConfirmResetRequested?.Invoke(this, async () =>
        {
            var reset = await _settingsService.ResetToDefaultsAsync();
            await LoadAsync();
            MotionBehavior.IsReducedMotion = reset.ReduceMotion;
            _notificationService.Show("Preferences reset", "Local settings restored to defaults.", ToastSeverity.Info);
        });
    }

    [RelayCommand]
    private void SignOut() => SignOutRequested?.Invoke(this, EventArgs.Empty);

    private async Task PersistCurrentAsync()
    {
        if (_isLoading) return;
        if (!PathValidator.TryValidateLocalDirectoryPath(DownloadDirectory, out _)) return;

        var updated = _settingsService.Current.Clone();
        updated.LaunchOnStartup = LaunchOnStartup;
        updated.ConfirmBeforeModRemoval = ConfirmBeforeModRemoval;
        updated.AutoCheckUpdates = AutoCheckUpdates;
        updated.DownloadDirectory = DownloadDirectory.Trim();
        updated.MaxConcurrentDownloads = MaxConcurrentDownloads;
        updated.CompactMode = CompactMode;
        updated.ReduceMotion = ReduceMotion;

        await _settingsService.SaveAsync(updated);
    }

    private void SyncAccount(UserSession? session)
    {
        AccountName = session?.DisplayName ?? "Not signed in";
        AccountEmail = session?.Email ?? "No active local session";
    }
}
