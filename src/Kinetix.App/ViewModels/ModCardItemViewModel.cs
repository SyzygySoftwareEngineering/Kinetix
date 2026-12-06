using CommunityToolkit.Mvvm.ComponentModel;
using Kinetix.Core.Models;

namespace Kinetix.App.ViewModels;

public partial class ModCardItemViewModel : ObservableObject
{
    public ModDefinition Definition { get; }

    public string Id => Definition.Id;
    public string Name => Definition.Name;
    public string ShortDescription => Definition.ShortDescription;
    public string FullDescription => Definition.FullDescription;
    public ModCategory Category => Definition.Category;
    public string CategoryDisplay => Definition.Category switch
    {
        ModCategory.ContextMenu => "Context Menu",
        _ => Definition.Category.ToString()
    };
    public string ThumbnailKey => Definition.ThumbnailKey;
    public string Author => Definition.Author;
    public string Version => Definition.Version;
    public string Compatibility => Definition.Compatibility;
    public bool IsRecommended => Definition.IsRecommended;
    public bool IsTrustedByKinetix => Definition.IsTrustedByKinetix;
    public string TrustLabel => IsTrustedByKinetix ? "Built-in" : "Unverified";
    public IReadOnlyList<string> Permissions => Definition.Permissions;
    public IReadOnlyList<string> Changelog => Definition.Changelog;
    public IReadOnlyList<string> Tags => Definition.Tags;
    public string SimulatedSizeLabel => $"{Definition.SimulatedSizeBytes / 1_000_000.0:F2} MB";

    [ObservableProperty]
    private ModInstallState _installState = ModInstallState.NotInstalled;

    [ObservableProperty]
    private double _downloadProgressPercent;

    [ObservableProperty]
    private Guid? _activeDownloadTaskId;

    [ObservableProperty]
    private bool _isEnabled;

    [ObservableProperty]
    private bool _hasBeenEnabledOnce;

    [ObservableProperty]
    private string _lastActionText = string.Empty;

    [ObservableProperty]
    private string _customConfigJson = "{}";

    [ObservableProperty]
    private double _averageRating;

    [ObservableProperty]
    private int _ratingCount;

    [ObservableProperty]
    private int? _currentUserRating;

    [ObservableProperty]
    private bool _canCurrentUserRate;

    [ObservableProperty]
    private string _ratingEligibilityHint = "Install & enable once to rate";

    public bool IsNotInstalled => InstallState == ModInstallState.NotInstalled;
    public bool IsDownloadingOrQueued => InstallState is ModInstallState.Queued or ModInstallState.Downloading;
    public bool IsInstalled => InstallState is ModInstallState.InstalledDisabled or ModInstallState.InstalledEnabled;
    public bool HasRatings => RatingCount > 0;

    public string RatingDisplayText => RatingCount > 0
        ? $"{AverageRating:F1} ({RatingCount} local)"
        : "No local ratings";

    public bool Star1Active => (CurrentUserRating ?? (int)Math.Round(AverageRating)) >= 1;
    public bool Star2Active => (CurrentUserRating ?? (int)Math.Round(AverageRating)) >= 2;
    public bool Star3Active => (CurrentUserRating ?? (int)Math.Round(AverageRating)) >= 3;
    public bool Star4Active => (CurrentUserRating ?? (int)Math.Round(AverageRating)) >= 4;
    public bool Star5Active => (CurrentUserRating ?? (int)Math.Round(AverageRating)) >= 5;

    public string StatusBadgeText => InstallState switch
    {
        ModInstallState.Queued => "Queued...",
        ModInstallState.Downloading => $"Installing {DownloadProgressPercent:F0}%",
        ModInstallState.InstalledEnabled => "Installed · Active",
        ModInstallState.InstalledDisabled => "Installed · Disabled",
        _ => IsTrustedByKinetix ? "Tier 1 · Trusted" : "Unverified"
    };

    public ModCardItemViewModel(ModDefinition definition)
    {
        Definition = definition;
    }

    public void SyncState(InstalledMod? installed, DownloadTask? activeTask)
    {
        if (activeTask is not null && activeTask.Status is DownloadStatus.Queued or DownloadStatus.Downloading)
        {
            ActiveDownloadTaskId = activeTask.TaskId;
            DownloadProgressPercent = activeTask.ProgressPercent;
            InstallState = activeTask.Status == DownloadStatus.Queued
                ? ModInstallState.Queued
                : ModInstallState.Downloading;
            IsEnabled = false;
            HasBeenEnabledOnce = installed?.HasBeenEnabledOnce ?? false;
            LastActionText = activeTask.Status == DownloadStatus.Queued ? "Queued for simulated download" : $"Downloading ({activeTask.ProgressPercent:F0}%)";
        }
        else if (installed is not null)
        {
            ActiveDownloadTaskId = null;
            DownloadProgressPercent = 100;
            IsEnabled = installed.IsEnabled;
            HasBeenEnabledOnce = installed.HasBeenEnabledOnce;
            InstallState = installed.IsEnabled ? ModInstallState.InstalledEnabled : ModInstallState.InstalledDisabled;
            LastActionText = installed.LastActionText;
            CustomConfigJson = installed.CustomConfigJson;
        }
        else
        {
            ActiveDownloadTaskId = null;
            DownloadProgressPercent = 0;
            IsEnabled = false;
            HasBeenEnabledOnce = false;
            InstallState = ModInstallState.NotInstalled;
            LastActionText = string.Empty;
        }

        OnPropertyChanged(nameof(IsNotInstalled));
        OnPropertyChanged(nameof(IsDownloadingOrQueued));
        OnPropertyChanged(nameof(IsInstalled));
        OnPropertyChanged(nameof(StatusBadgeText));
    }

    public void SyncRating(ModRatingSummary? summary, bool isGuestOrSignedOut)
    {
        AverageRating = summary?.AverageStars ?? 0;
        RatingCount = summary?.RatingCount ?? 0;
        CurrentUserRating = summary?.CurrentUserStars;

        if (isGuestOrSignedOut)
        {
            CanCurrentUserRate = false;
            RatingEligibilityHint = "Sign in with a local account to rate (guests cannot rate)";
        }
        else if (!HasBeenEnabledOnce)
        {
            CanCurrentUserRate = false;
            RatingEligibilityHint = "Install and enable this mod once to rate it";
        }
        else
        {
            CanCurrentUserRate = true;
            RatingEligibilityHint = CurrentUserRating.HasValue
                ? $"Your rating: {CurrentUserRating}/5 (click to update)"
                : "Click a star to rate this mod";
        }

        OnPropertyChanged(nameof(HasRatings));
        OnPropertyChanged(nameof(RatingDisplayText));
        OnPropertyChanged(nameof(Star1Active));
        OnPropertyChanged(nameof(Star2Active));
        OnPropertyChanged(nameof(Star3Active));
        OnPropertyChanged(nameof(Star4Active));
        OnPropertyChanged(nameof(Star5Active));
    }
}
