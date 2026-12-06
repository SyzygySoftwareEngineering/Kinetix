namespace Kinetix.Core.Models;

public enum DownloadStatus
{
    Queued,
    Downloading,
    Completed,
    Cancelled,
    Failed
}

public sealed class DownloadTask
{
    public Guid TaskId { get; init; } = Guid.NewGuid();
    public string ModId { get; init; } = string.Empty;
    public string ModName { get; init; } = string.Empty;
    public string Version { get; init; } = string.Empty;
    public long TotalBytes { get; init; }
    public long DownloadedBytes { get; set; }
    public double ProgressPercent => TotalBytes <= 0 ? 0 : Math.Clamp((double)DownloadedBytes / TotalBytes * 100.0, 0, 100);
    public DownloadStatus Status { get; set; } = DownloadStatus.Queued;
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAtUtc { get; init; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }
}
