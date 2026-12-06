using Kinetix.Core.Models;

namespace Kinetix.Core.Interfaces;

public interface IPasswordHasher
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string storedHash);
}

public interface ISessionService
{
    UserSession? CurrentSession { get; }
    event EventHandler<UserSession?>? SessionChanged;

    Task<UserSession> CreateSessionAsync(UserAccount account, CancellationToken cancellationToken = default);
    Task<UserSession> CreateExternalSessionAsync(
        string displayName,
        string emailOrHandle,
        string normalizedIdentityKey,
        AuthProvider provider,
        string externalAccessToken,
        string? avatarUrl = null,
        CancellationToken cancellationToken = default);
    UserSession StartGuestSession();
    Task<UserSession?> RestoreSessionAsync(CancellationToken cancellationToken = default);
    Task ClearSessionAsync(CancellationToken cancellationToken = default);
}

public interface IAuthService
{
    Task<AuthResult> RegisterAsync(string displayName, string email, string password, string confirmPassword, CancellationToken cancellationToken = default);
    Task<AuthResult> LoginAsync(string email, string password, CancellationToken cancellationToken = default);
    Task<UserSession> ContinueAsGuestAsync(CancellationToken cancellationToken = default);
    Task<UserSession?> TryRestoreSessionAsync(CancellationToken cancellationToken = default);
    Task SignOutAsync(CancellationToken cancellationToken = default);
}

public interface IGitHubAuthService
{
    Task<(bool Succeeded, GitHubDeviceCodeInfo? CodeInfo, string? ErrorMessage)> StartDeviceFlowAsync(
        string clientId,
        CancellationToken cancellationToken = default);

    Task<AuthResult> PollForDeviceTokenAsync(
        string clientId,
        GitHubDeviceCodeInfo codeInfo,
        CancellationToken cancellationToken = default);
}

public interface IModRatingService
{
    event EventHandler? RatingsChanged;

    Task<ModRatingSummary> GetSummaryAsync(string modId, Guid? currentUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<string, ModRatingSummary>> GetAllSummariesAsync(Guid? currentUserId, CancellationToken cancellationToken = default);
    Task<(bool Succeeded, string? ErrorMessage)> SubmitRatingAsync(string modId, int stars, CancellationToken cancellationToken = default);
}

public interface IModReportService
{
    Task<(bool Succeeded, string? ErrorMessage)> SubmitReportAsync(
        string modId,
        string reason,
        string details,
        CancellationToken cancellationToken = default);
}

public interface IRegistryAdapter
{
    (bool Exists, string ValueKind, object? Value) ReadCurrentUserValue(string relativeSubKeyPath, string valueName);
    void WriteCurrentUserValue(string relativeSubKeyPath, string valueName, string valueKind, object value);
    void DeleteCurrentUserValue(string relativeSubKeyPath, string valueName);
    void BroadcastSettingChange(string area = "Environment");
}

public interface ITaskbarCompositionAdapter
{
    bool ApplyTaskbarStyle(string style, int opacityPercent);
    void RestoreDefaultTaskbar();
}

public interface IFloatingDockAdapter
{
    void Apply(FloatingDockOptions options);
    void Stop();
}

public interface IModRuntimeService
{
    Task<ModExecutionResult> ApplyModAsync(ModDefinition mod, string configJson, CancellationToken cancellationToken = default);
    Task<ModExecutionResult> RevertModAsync(string modId, CancellationToken cancellationToken = default);
    Task StartActiveLiveModsAsync(CancellationToken cancellationToken = default);
    Task RevertAllModsForSafeModeAsync(CancellationToken cancellationToken = default);
    void StopLiveLoops();
}

public interface IModCatalogService
{
    IReadOnlyList<ModDefinition> GetAllMods();
    ModDefinition? GetById(string modId);
    IReadOnlyList<ModDefinition> QueryMods(string? searchQuery, ModCategory category, ModSortOption sort);
}

public interface IInstalledModService
{
    event EventHandler? InstalledModsChanged;

    Task<IReadOnlyList<InstalledMod>> GetInstalledModsAsync(CancellationToken cancellationToken = default);
    Task<InstalledMod?> GetByModIdAsync(string modId, CancellationToken cancellationToken = default);
    Task<InstalledMod> MarkInstalledAsync(ModDefinition mod, bool enabled = true, CancellationToken cancellationToken = default);
    Task<bool> SetEnabledAsync(string modId, bool isEnabled, CancellationToken cancellationToken = default);
    Task<bool> SaveConfigAsync(string modId, string configJson, CancellationToken cancellationToken = default);
    Task<bool> RemoveModAsync(string modId, CancellationToken cancellationToken = default);
}

public interface IDownloadQueueService
{
    event EventHandler? QueueChanged;

    IReadOnlyList<DownloadTask> GetTasks();
    DownloadTask? GetActiveOrLatestTaskForMod(string modId);
    Task<DownloadTask> EnqueueInstallAsync(ModDefinition mod, CancellationToken cancellationToken = default);
    Task<bool> CancelDownloadAsync(Guid taskId, CancellationToken cancellationToken = default);
    Task ClearCompletedAsync(CancellationToken cancellationToken = default);
}

public interface IUpdateFeedProvider
{
    string ProviderName { get; }
    Task<UpdateInfo> FetchLatestUpdateInfoAsync(string currentVersion, CancellationToken cancellationToken = default);
    Task<(bool Success, string VerifiedSha256, string Message)> DownloadAndVerifySimulatedPackageAsync(
        UpdateInfo updateInfo,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default);
}

public interface IUpdateService
{
    event EventHandler<UpdateInfo>? UpdateInfoChanged;

    UpdateInfo CurrentUpdate { get; }
    bool IsUpdateAvailable { get; }

    Task<UpdateInfo> CheckForUpdatesAsync(CancellationToken cancellationToken = default);
    Task<bool> DownloadAndVerifyUpdateAsync(IProgress<double>? progress = null, CancellationToken cancellationToken = default);
    Task ApplySimulatedUpdateAsync(IProgress<double>? progress = null, CancellationToken cancellationToken = default);
    void SetMockUpdateAvailable(bool available);
}

public interface ISystemInfoService
{
    Task<SystemInfoSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default);
}

public interface ISettingsService
{
    event EventHandler<AppSettings>? SettingsChanged;

    AppSettings Current { get; }
    Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default);
    Task<AppSettings> ResetToDefaultsAsync(CancellationToken cancellationToken = default);
    string GetLogsDirectoryPath();
    Task<string> ExportSanitizedDiagnosticsAsync(CancellationToken cancellationToken = default);
}

public interface INotificationService
{
    IReadOnlyList<ToastNotification> ActiveToasts { get; }
    event EventHandler? ToastsChanged;

    void Show(string title, string message, ToastSeverity severity = ToastSeverity.Info);
    void Dismiss(Guid id);
}

public interface INavigationService
{
    AppRoute CurrentRoute { get; }
    string? CurrentModDetailId { get; }
    event EventHandler? NavigationChanged;

    void NavigateTo(AppRoute route);
    void NavigateToModDetail(string modId, AppRoute returnRoute = AppRoute.Gallery);
    void GoBack();
}

public interface IMotionService
{
    bool IsReducedMotionEnabled { get; }
    event EventHandler? MotionPreferenceChanged;

    TimeSpan ScaleDuration(TimeSpan normalDuration);
}
