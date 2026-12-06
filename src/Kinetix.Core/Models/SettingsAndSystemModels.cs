namespace Kinetix.Core.Models;

public sealed class AppSettings
{
    public bool LaunchOnStartup { get; set; }
    public bool ConfirmBeforeModRemoval { get; set; } = true;
    public bool AutoCheckUpdates { get; set; } = true;
    public string DownloadDirectory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Kinetix",
        "Downloads");
    public int MaxConcurrentDownloads { get; set; } = 2;
    public bool CompactMode { get; set; }
    public bool ReduceMotion { get; set; }
    public bool MockUpdateAvailableForDev { get; set; } = true;
    public string GitHubOAuthClientId { get; set; } = string.Empty;

    public AppSettings Clone() => new()
    {
        LaunchOnStartup = LaunchOnStartup,
        ConfirmBeforeModRemoval = ConfirmBeforeModRemoval,
        AutoCheckUpdates = AutoCheckUpdates,
        DownloadDirectory = DownloadDirectory,
        MaxConcurrentDownloads = MaxConcurrentDownloads,
        CompactMode = CompactMode,
        ReduceMotion = ReduceMotion,
        MockUpdateAvailableForDev = MockUpdateAvailableForDev,
        GitHubOAuthClientId = GitHubOAuthClientId
    };
}

public sealed class SystemInfoSnapshot
{
    public string OsName { get; init; } = "Unavailable";
    public string OsEdition { get; init; } = "Unavailable";
    public string OsBuild { get; init; } = "Unavailable";
    public string CpuName { get; init; } = "Unavailable";
    public double? CpuUsagePercent { get; init; }
    public double? RamTotalGb { get; init; }
    public double? RamUsedGb { get; init; }
    public double? RamUsagePercent { get; init; }
    public string StorageSummary { get; init; } = "Unavailable";
    public double? StorageUsedPercent { get; init; }
    public string GpuName { get; init; } = "Unavailable";
    public DateTime CapturedAtUtc { get; init; } = DateTime.UtcNow;
}

public enum ToastSeverity
{
    Info,
    Success,
    Warning,
    Error
}

public sealed class ToastNotification
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Title { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public ToastSeverity Severity { get; init; } = ToastSeverity.Info;
    public DateTime CreatedAtUtc { get; init; } = DateTime.UtcNow;
}

public sealed record StartupStepProgress(string StepName, double Fraction);
