namespace Kinetix.Core.Models;

public enum ModCategory
{
    All,
    Taskbar,
    Explorer,
    ContextMenu,
    Windowing,
    Performance,
    Visual,
    System
}

public enum ModSortOption
{
    Recommended,
    RecentlyAdded,
    NameAscending,
    NameDescending
}

public enum ModTrustFilter
{
    All,
    TrustedOnly,
    UnverifiedOnly
}

public enum ModInstallFilter
{
    All,
    NotInstalled,
    InstalledOnly
}

public enum ModInstallState
{
    NotInstalled,
    Queued,
    Downloading,
    InstalledDisabled,
    InstalledEnabled,
    Removing
}

public enum ModConfigFieldType
{
    Toggle,
    Slider,
    Choice
}

public sealed class ModConfigField
{
    public string Key { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public ModConfigFieldType FieldType { get; init; }
    public string DefaultValue { get; init; } = string.Empty;
    public double Min { get; init; }
    public double Max { get; init; } = 100;
    public IReadOnlyList<string> Choices { get; init; } = Array.Empty<string>();
}

public sealed class ModDefinition
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string ShortDescription { get; init; } = string.Empty;
    public string FullDescription { get; init; } = string.Empty;
    public ModCategory Category { get; init; }
    public IReadOnlyList<string> Tags { get; init; } = Array.Empty<string>();
    public string ThumbnailKey { get; init; } = string.Empty;
    public string Author { get; init; } = string.Empty;
    public string Version { get; init; } = string.Empty;
    public string Compatibility { get; init; } = string.Empty;
    public IReadOnlyList<string> Permissions { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Changelog { get; init; } = Array.Empty<string>();
    public IReadOnlyList<ModConfigField> ConfigSchema { get; init; } = Array.Empty<ModConfigField>();
    public bool RequiresLiveLoop { get; init; }
    public bool IsRecommended { get; init; }
    public DateTime AddedDateUtc { get; init; }
    public long SimulatedSizeBytes { get; init; }
    public bool IsTrustedByKinetix { get; init; } = true;
    public bool IsDemoData { get; init; }
}

public sealed class InstalledMod
{
    public string ModId { get; init; } = string.Empty;
    public string InstalledVersion { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public bool HasBeenEnabledOnce { get; set; }
    public DateTime InstalledAtUtc { get; init; }
    public DateTime LastUpdatedAtUtc { get; set; }
    public string LastActionText { get; set; } = string.Empty;
    public string CustomConfigJson { get; set; } = "{}";
    public bool IsSimulated { get; init; }
}

public sealed class ModBackupEntry
{
    public Guid Id { get; init; }
    public string ModId { get; init; } = string.Empty;
    public string RegistryPath { get; init; } = string.Empty;
    public string ValueName { get; init; } = string.Empty;
    public bool ExistedOriginally { get; init; }
    public string ValueKind { get; init; } = "DWord";
    public string? OriginalValueJson { get; init; }
    public DateTime CapturedAtUtc { get; init; }
}

public sealed class ModReportEntry
{
    public Guid Id { get; init; }
    public string ModId { get; init; } = string.Empty;
    public Guid ReporterUserId { get; init; }
    public string ReporterName { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public string Details { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
}

public sealed class ModExecutionResult
{
    public bool Succeeded { get; init; }
    public string Message { get; init; } = string.Empty;
    public bool RequiresExplorerNotice { get; init; }

    public static ModExecutionResult Ok(string message, bool requiresExplorerNotice = false) => new()
    {
        Succeeded = true,
        Message = message,
        RequiresExplorerNotice = requiresExplorerNotice
    };

    public static ModExecutionResult Fail(string message) => new()
    {
        Succeeded = false,
        Message = message
    };
}

public sealed class ModRating
{
    public string ModId { get; init; } = string.Empty;
    public Guid UserId { get; init; }
    public int Stars { get; init; }
    public DateTime UpdatedAtUtc { get; init; }
}

public sealed class ModRatingSummary
{
    public string ModId { get; init; } = string.Empty;
    public double AverageStars { get; init; }
    public int RatingCount { get; init; }
    public int? CurrentUserStars { get; init; }
}

public sealed class FloatingDockOptions
{
    public string Style { get; init; } = "Plastic Morphism";
    public string Position { get; init; } = "Bottom";
    public int IconSize { get; init; } = 38;
    public int OpacityPercent { get; init; } = 92;
    public int EdgeMargin { get; init; } = 12;
    public bool HoverZoom { get; init; } = true;
    public bool ShowClock { get; init; } = true;
    public bool AutoHideOnMaximized { get; init; } = true;
    public bool HideNativeTaskbar { get; init; } = false;
}
