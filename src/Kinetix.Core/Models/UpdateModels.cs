namespace Kinetix.Core.Models;

public enum UpdateState
{
    Idle,
    Checking,
    UpToDate,
    UpdateAvailable,
    Downloading,
    Verifying,
    ReadyToInstall,
    Applying,
    Failed
}

public sealed class UpdateInfo
{
    public string CurrentVersion { get; init; } = "0.1.0";
    public string AvailableVersion { get; init; } = "0.1.0";
    public string Channel { get; init; } = "Local Dev · Mock Provider";
    public string ReleaseNotes { get; init; } = string.Empty;
    public string ExpectedSha256 { get; init; } = string.Empty;
    public string? VerifiedSha256 { get; set; }
    public bool IsChecksumVerified { get; set; }
    public bool IsSimulated { get; init; } = true;
    public UpdateState State { get; set; } = UpdateState.Idle;
    public string? StatusMessage { get; set; }
    public DateTime? LastCheckedUtc { get; set; }
}
