using System.Security.Cryptography;
using System.Text;
using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;
using Microsoft.Extensions.Logging;

namespace Kinetix.Infrastructure.Services;

public sealed class MockUpdateFeedProvider(ISettingsService settingsService) : IUpdateFeedProvider
{
    public string ProviderName => "Local Dev · Mock Update Feed";

    private static readonly byte[] DeterministicDemoPayload =
        Encoding.UTF8.GetBytes("KINETIX_DEMO_UPDATE_PACKAGE_v0.2.0_UI_SIMULATION_ONLY");

    private static readonly string DeterministicExpectedHash =
        Convert.ToHexString(SHA256.HashData(DeterministicDemoPayload));

    public async Task<UpdateInfo> FetchLatestUpdateInfoAsync(string currentVersion, CancellationToken cancellationToken = default)
    {
        await Task.Delay(220, cancellationToken).ConfigureAwait(false);

        bool available = settingsService.Current.MockUpdateAvailableForDev;
        if (!available)
        {
            return new UpdateInfo
            {
                CurrentVersion = currentVersion,
                AvailableVersion = currentVersion,
                Channel = ProviderName,
                ReleaseNotes = "No simulated update is active. Enable 'Simulate available update' on the Updates page to test the update flow.",
                ExpectedSha256 = string.Empty,
                IsSimulated = true,
                State = UpdateState.UpToDate,
                StatusMessage = "Kinetix is up to date (local mock check).",
                LastCheckedUtc = DateTime.UtcNow
            };
        }

        return new UpdateInfo
        {
            CurrentVersion = currentVersion,
            AvailableVersion = "0.2.0-demo",
            Channel = ProviderName,
            ReleaseNotes =
                "Demo Update 0.2.0-demo (Simulated):\n" +
                "• Demonstrates available-update detection and bottom-left sidebar trigger.\n" +
                "• Demonstrates deterministic SHA-256 checksum verification before restart.\n" +
                "• No real files or binaries are replaced in this milestone.",
            ExpectedSha256 = DeterministicExpectedHash,
            IsSimulated = true,
            State = UpdateState.UpdateAvailable,
            StatusMessage = "Simulated update 0.2.0-demo is available.",
            LastCheckedUtc = DateTime.UtcNow
        };
    }

    public async Task<(bool Success, string VerifiedSha256, string Message)> DownloadAndVerifySimulatedPackageAsync(
        UpdateInfo updateInfo,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        string tempPackagePath = Path.Combine(Path.GetTempPath(), $"kinetix-demo-update-{Guid.NewGuid():N}.pkg");
        try
        {
            for (int i = 1; i <= 10; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await Task.Delay(90, cancellationToken).ConfigureAwait(false);
                progress?.Report(i * 0.08);
            }

            await File.WriteAllBytesAsync(tempPackagePath, DeterministicDemoPayload, cancellationToken).ConfigureAwait(false);
            progress?.Report(0.9);

            byte[] fileBytes = await File.ReadAllBytesAsync(tempPackagePath, cancellationToken).ConfigureAwait(false);
            string actualSha256 = Convert.ToHexString(SHA256.HashData(fileBytes));
            progress?.Report(1.0);

            bool matches = string.Equals(actualSha256, updateInfo.ExpectedSha256, StringComparison.OrdinalIgnoreCase);
            return matches
                ? (true, actualSha256, "Simulated package SHA-256 checksum verified.")
                : (false, actualSha256, "Simulated checksum verification failed.");
        }
        finally
        {
            try
            {
                if (File.Exists(tempPackagePath))
                    File.Delete(tempPackagePath);
            }
            catch
            {

            }
        }
    }
}

public sealed class GitHubReleaseFeedProviderStub : IUpdateFeedProvider
{
    public string ProviderName => "GitHub Releases (Future Integration Stub)";

    public Task<UpdateInfo> FetchLatestUpdateInfoAsync(string currentVersion, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(
            "GitHub Releases update feed is not configured in this initial UI-first milestone. " +
            "Configure a repository owner/repo, semantic version parser, rate-limit handling, and signature/SHA-256 verification before enabling.");

    public Task<(bool Success, string VerifiedSha256, string Message)> DownloadAndVerifySimulatedPackageAsync(
        UpdateInfo updateInfo,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Live GitHub asset downloads are disabled in this milestone.");
}

public sealed class UpdateService(
    IUpdateFeedProvider feedProvider,
    ISettingsService settingsService,
    INotificationService notificationService,
    ILogger<UpdateService> logger) : IUpdateService
{
    public const string CurrentAppVersion = "0.1.0-beta";

    private UpdateInfo _currentUpdate = new()
    {
        CurrentVersion = CurrentAppVersion,
        AvailableVersion = CurrentAppVersion,
        Channel = feedProvider.ProviderName,
        State = UpdateState.Idle,
        IsSimulated = true
    };

    public event EventHandler<UpdateInfo>? UpdateInfoChanged;

    public UpdateInfo CurrentUpdate => _currentUpdate;
    public bool IsUpdateAvailable =>
        _currentUpdate.State is UpdateState.UpdateAvailable or UpdateState.Downloading or UpdateState.Verifying or UpdateState.ReadyToInstall or UpdateState.Applying;

    public async Task<UpdateInfo> CheckForUpdatesAsync(CancellationToken cancellationToken = default)
    {
        SetUpdateState(new UpdateInfo
        {
            CurrentVersion = CurrentAppVersion,
            AvailableVersion = _currentUpdate.AvailableVersion,
            Channel = feedProvider.ProviderName,
            State = UpdateState.Checking,
            StatusMessage = "Checking update feed...",
            IsSimulated = true,
            LastCheckedUtc = DateTime.UtcNow
        });

        try
        {
            var latest = await feedProvider.FetchLatestUpdateInfoAsync(CurrentAppVersion, cancellationToken).ConfigureAwait(false);
            SetUpdateState(latest);
            return latest;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Update check failed.");
            var failed = new UpdateInfo
            {
                CurrentVersion = CurrentAppVersion,
                AvailableVersion = CurrentAppVersion,
                Channel = feedProvider.ProviderName,
                State = UpdateState.Failed,
                StatusMessage = "Could not check for updates.",
                IsSimulated = true,
                LastCheckedUtc = DateTime.UtcNow
            };
            SetUpdateState(failed);
            notificationService.Show("Update check failed", "Could not check update feed.", ToastSeverity.Error);
            return failed;
        }
    }

    public async Task<bool> DownloadAndVerifyUpdateAsync(IProgress<double>? progress = null, CancellationToken cancellationToken = default)
    {
        if (_currentUpdate.State != UpdateState.UpdateAvailable && _currentUpdate.State != UpdateState.ReadyToInstall)
            return false;

        SetUpdateState(CloneWithState(_currentUpdate, UpdateState.Downloading, "Downloading simulated update package..."));

        var result = await feedProvider.DownloadAndVerifySimulatedPackageAsync(_currentUpdate, progress, cancellationToken)
            .ConfigureAwait(false);

        if (!result.Success)
        {
            SetUpdateState(CloneWithState(_currentUpdate, UpdateState.Failed, result.Message));
            notificationService.Show("Update verification failed", result.Message, ToastSeverity.Error);
            return false;
        }

        var ready = new UpdateInfo
        {
            CurrentVersion = _currentUpdate.CurrentVersion,
            AvailableVersion = _currentUpdate.AvailableVersion,
            Channel = _currentUpdate.Channel,
            ReleaseNotes = _currentUpdate.ReleaseNotes,
            ExpectedSha256 = _currentUpdate.ExpectedSha256,
            VerifiedSha256 = result.VerifiedSha256,
            IsChecksumVerified = true,
            IsSimulated = true,
            State = UpdateState.ReadyToInstall,
            StatusMessage = result.Message,
            LastCheckedUtc = DateTime.UtcNow
        };
        SetUpdateState(ready);
        return true;
    }

    public async Task ApplySimulatedUpdateAsync(IProgress<double>? progress = null, CancellationToken cancellationToken = default)
    {
        if (!_currentUpdate.IsChecksumVerified)
            throw new InvalidOperationException("Cannot apply update without verified checksum.");

        SetUpdateState(CloneWithState(_currentUpdate, UpdateState.Applying, "Applying simulated update..."));
        for (int i = 1; i <= 15; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Delay(120, cancellationToken).ConfigureAwait(false);
            progress?.Report((double)i / 15.0);
        }

        var updatedSettings = settingsService.Current.Clone();
        updatedSettings.MockUpdateAvailableForDev = false;
        await settingsService.SaveAsync(updatedSettings, cancellationToken).ConfigureAwait(false);

        SetUpdateState(new UpdateInfo
        {
            CurrentVersion = CurrentAppVersion,
            AvailableVersion = CurrentAppVersion,
            Channel = feedProvider.ProviderName,
            ReleaseNotes = "Simulated update transition completed. App binary remains 0.1.0 (UI simulation only).",
            State = UpdateState.UpToDate,
            StatusMessage = "Simulated update completed.",
            IsSimulated = true,
            LastCheckedUtc = DateTime.UtcNow
        });

        notificationService.Show("Update simulation complete", "Returned to Kinetix after simulated restart.", ToastSeverity.Success);
    }

    public void SetMockUpdateAvailable(bool available)
    {
        var updated = settingsService.Current.Clone();
        updated.MockUpdateAvailableForDev = available;
        _ = settingsService.SaveAsync(updated);
        _ = CheckForUpdatesAsync();
    }

    private void SetUpdateState(UpdateInfo info)
    {
        _currentUpdate = info;
        UpdateInfoChanged?.Invoke(this, info);
    }

    private static UpdateInfo CloneWithState(UpdateInfo src, UpdateState state, string msg) => new()
    {
        CurrentVersion = src.CurrentVersion,
        AvailableVersion = src.AvailableVersion,
        Channel = src.Channel,
        ReleaseNotes = src.ReleaseNotes,
        ExpectedSha256 = src.ExpectedSha256,
        VerifiedSha256 = src.VerifiedSha256,
        IsChecksumVerified = src.IsChecksumVerified,
        IsSimulated = src.IsSimulated,
        State = state,
        StatusMessage = msg,
        LastCheckedUtc = src.LastCheckedUtc
    };
}

public sealed class UnconfiguredUpdateFeedProvider : IUpdateFeedProvider
{
    public string ProviderName => "Release source pending";
    public Task<UpdateInfo> FetchLatestUpdateInfoAsync(string currentVersion, CancellationToken cancellationToken = default)
        => Task.FromResult(new UpdateInfo
        {
            CurrentVersion = currentVersion,
            AvailableVersion = currentVersion,
            Channel = ProviderName,
            State = UpdateState.Idle,
            IsSimulated = false,
            StatusMessage = "App updates are not configured yet.",
            ReleaseNotes = "A published release source is required to download app updates.",
            LastCheckedUtc = DateTime.UtcNow
        });
    public Task<(bool Success, string VerifiedSha256, string Message)> DownloadAndVerifySimulatedPackageAsync(
        UpdateInfo info, IProgress<double>? progress = null, CancellationToken cancellationToken = default)
        => Task.FromResult((false, string.Empty, "A verified release source is required."));
}
