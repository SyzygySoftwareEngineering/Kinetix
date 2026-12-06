using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;

namespace Kinetix.Infrastructure.Services;

public sealed class Tier1ModCatalogService : IModCatalogService
{
    private static readonly IReadOnlyList<ModDefinition> Mods =
    [
        new ModDefinition
        {
            Id = "transparent-taskbar",
            Name = "Transparent Taskbar",
            ShortDescription = "Apply Clear, Blur, Acrylic, or Matte translucency to the Windows taskbar in real time.",
            FullDescription = "Uses the native Win32 SetWindowCompositionAttribute API on Shell_TrayWnd and secondary monitor taskbars with customizable backdrop style and opacity. Restores the default Windows taskbar immediately when disabled or removed.",
            Category = ModCategory.Taskbar,
            Tags = ["taskbar", "transparent", "blur", "acrylic", "matte", "win32"],
            ThumbnailKey = "transparent-taskbar",
            Author = "Kinetix Core",
            Version = "1.0.0",
            Compatibility = "Windows 10 (1903+) · Windows 11",
            Permissions =
            [
                "Win32: SetWindowCompositionAttribute on Shell_TrayWnd",
                "Background live refresh while enabled (no admin required)"
            ],
            Changelog =
            [
                "v1.0.0 — Initial Tier 1 release with Clear, Blur, Acrylic, and Matte modes + multi-monitor support."
            ],
            ConfigSchema =
            [
                new ModConfigField
                {
                    Key = "style",
                    Label = "Backdrop Style",
                    Description = "Visual composition mode applied to the Windows taskbar.",
                    FieldType = ModConfigFieldType.Choice,
                    DefaultValue = "Clear",
                    Choices = ["Clear", "Blur", "Acrylic", "Matte"]
                },
                new ModConfigField
                {
                    Key = "opacity",
                    Label = "Tint Opacity (%)",
                    Description = "Controls darkness tint on Clear/Blur/Acrylic/Matte surfaces.",
                    FieldType = ModConfigFieldType.Slider,
                    DefaultValue = "25",
                    Min = 0,
                    Max = 100
                }
            ],
            RequiresLiveLoop = true,
            IsRecommended = true,
            IsTrustedByKinetix = true,
            AddedDateUtc = new DateTime(2026, 12, 01, 0, 0, 0, DateTimeKind.Utc),
            SimulatedSizeBytes = 640_000
        },
        new ModDefinition
        {
            Id = "taskbar-clock-seconds",
            Name = "Taskbar Clock Seconds",
            ShortDescription = "Display live seconds in the Windows system tray clock.",
            FullDescription = "Toggles HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced\\ShowSecondsInSystemClock and broadcasts a Windows shell setting update. Automatically restores your prior setting on disable or removal.",
            Category = ModCategory.Taskbar,
            Tags = ["taskbar", "clock", "seconds", "tray", "time"],
            ThumbnailKey = "taskbar-clock-seconds",
            Author = "Kinetix Core",
            Version = "1.0.0",
            Compatibility = "Windows 10 · Windows 11 (22H2+)",
            Permissions =
            [
                "Registry (HKCU): Explorer\\Advanced\\ShowSecondsInSystemClock",
                "Win32: Broadcast WM_SETTINGCHANGE"
            ],
            Changelog =
            [
                "v1.0.0 — Tier 1 release with automatic SQLite backup & restore."
            ],
            ConfigSchema =
            [
                new ModConfigField
                {
                    Key = "showSeconds",
                    Label = "Show seconds in taskbar clock",
                    Description = "Enables seconds precision in the system tray clock.",
                    FieldType = ModConfigFieldType.Toggle,
                    DefaultValue = "true"
                }
            ],
            IsRecommended = true,
            IsTrustedByKinetix = true,
            AddedDateUtc = new DateTime(2026, 12, 02, 0, 0, 0, DateTimeKind.Utc),
            SimulatedSizeBytes = 320_000
        },
        new ModDefinition
        {
            Id = "explorer-developer-tweaks",
            Name = "Explorer Extensions & Hidden Files",
            ShortDescription = "Show file extensions, reveal hidden items, and open File Explorer to This PC.",
            FullDescription = "Configures developer-friendly File Explorer defaults under HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced (HideFileExt, Hidden, LaunchTo) and notifies Explorer immediately.",
            Category = ModCategory.Explorer,
            Tags = ["explorer", "extensions", "hidden", "developer", "this pc"],
            ThumbnailKey = "explorer-developer-tweaks",
            Author = "Kinetix Core",
            Version = "1.0.0",
            Compatibility = "Windows 10 · Windows 11",
            Permissions =
            [
                "Registry (HKCU): Explorer\\Advanced\\HideFileExt",
                "Registry (HKCU): Explorer\\Advanced\\Hidden",
                "Registry (HKCU): Explorer\\Advanced\\LaunchTo"
            ],
            Changelog =
            [
                "v1.0.0 — Tier 1 release with per-option toggles and full rollback."
            ],
            ConfigSchema =
            [
                new ModConfigField
                {
                    Key = "showExtensions",
                    Label = "Always show file name extensions",
                    Description = "Sets HideFileExt = 0 in File Explorer.",
                    FieldType = ModConfigFieldType.Toggle,
                    DefaultValue = "true"
                },
                new ModConfigField
                {
                    Key = "showHiddenFiles",
                    Label = "Show hidden files and folders",
                    Description = "Sets Hidden = 1 in File Explorer.",
                    FieldType = ModConfigFieldType.Toggle,
                    DefaultValue = "true"
                },
                new ModConfigField
                {
                    Key = "openToThisPc",
                    Label = "Open File Explorer to This PC",
                    Description = "Sets LaunchTo = 1 instead of Quick Access / Home.",
                    FieldType = ModConfigFieldType.Toggle,
                    DefaultValue = "true"
                }
            ],
            IsRecommended = true,
            IsTrustedByKinetix = true,
            AddedDateUtc = new DateTime(2026, 12, 03, 0, 0, 0, DateTimeKind.Utc),
            SimulatedSizeBytes = 410_000
        },
        new ModDefinition
        {
            Id = "disable-windows-tips",
            Name = "Disable Windows Tips & Suggestions",
            ShortDescription = "Silence Windows welcome tips, Start suggestions, and lock-screen promotional nudges.",
            FullDescription = "Disables promotional ContentDeliveryManager flags under HKCU (SubscribedContent-338389Enabled, SystemPaneSuggestionsEnabled, SoftLandingEnabled) without removing any Windows components.",
            Category = ModCategory.Performance,
            Tags = ["tips", "suggestions", "start", "clean", "performance", "privacy"],
            ThumbnailKey = "disable-windows-tips",
            Author = "Kinetix Core",
            Version = "1.0.0",
            Compatibility = "Windows 10 · Windows 11",
            Permissions =
            [
                "Registry (HKCU): ContentDeliveryManager suggestion flags"
            ],
            Changelog =
            [
                "v1.0.0 — Safe HKCU-only suggestion suppression with instant rollback."
            ],
            ConfigSchema =
            [
                new ModConfigField
                {
                    Key = "disableTips",
                    Label = "Disable Windows tips & tricks",
                    Description = "Sets SoftLandingEnabled = 0.",
                    FieldType = ModConfigFieldType.Toggle,
                    DefaultValue = "true"
                },
                new ModConfigField
                {
                    Key = "disableStartSuggestions",
                    Label = "Disable Start menu app suggestions",
                    Description = "Sets SystemPaneSuggestionsEnabled = 0.",
                    FieldType = ModConfigFieldType.Toggle,
                    DefaultValue = "true"
                },
                new ModConfigField
                {
                    Key = "disableSpotlightNudges",
                    Label = "Disable Windows Spotlight & welcome nudges",
                    Description = "Sets SubscribedContent-338389Enabled = 0 and SubscribedContent-310093Enabled = 0.",
                    FieldType = ModConfigFieldType.Toggle,
                    DefaultValue = "true"
                }
            ],
            IsRecommended = true,
            IsTrustedByKinetix = true,
            AddedDateUtc = new DateTime(2026, 12, 03, 12, 0, 0, DateTimeKind.Utc),
            SimulatedSizeBytes = 380_000
        },
        new ModDefinition
        {
            Id = "titlebar-accent-color",
            Name = "Active Title Bar Accent",
            ShortDescription = "Apply your Windows accent color to active window title bars and borders.",
            FullDescription = "Controls HKCU\\Software\\Microsoft\\Windows\\DWM\\ColorPrevalence and Themes\\Personalize\\ColorPrevalence, then broadcasts a theme setting change to DWM.",
            Category = ModCategory.Visual,
            Tags = ["visual", "titlebar", "dwm", "accent", "borders"],
            ThumbnailKey = "titlebar-accent-color",
            Author = "Kinetix Core",
            Version = "1.0.0",
            Compatibility = "Windows 10 · Windows 11",
            Permissions =
            [
                "Registry (HKCU): Software\\Microsoft\\Windows\\DWM\\ColorPrevalence",
                "Registry (HKCU): Themes\\Personalize\\ColorPrevalence"
            ],
            Changelog =
            [
                "v1.0.0 — Tier 1 DWM title-bar accent tweak with rollback."
            ],
            ConfigSchema =
            [
                new ModConfigField
                {
                    Key = "accentOnTitleBars",
                    Label = "Show accent color on title bars and window borders",
                    Description = "Sets DWM\\ColorPrevalence = 1.",
                    FieldType = ModConfigFieldType.Toggle,
                    DefaultValue = "true"
                },
                new ModConfigField
                {
                    Key = "accentOnTaskbar",
                    Label = "Show accent color on Start & taskbar (when supported)",
                    Description = "Sets Personalize\\ColorPrevalence = 1.",
                    FieldType = ModConfigFieldType.Toggle,
                    DefaultValue = "false"
                }
            ],
            IsRecommended = false,
            IsTrustedByKinetix = true,
            AddedDateUtc = new DateTime(2026, 12, 04, 0, 0, 0, DateTimeKind.Utc),
            SimulatedSizeBytes = 350_000
        },
        new ModDefinition
        {
            Id = "floating-dock",
            Name = "Floating Dock",
            ShortDescription = "Replace or complement the Windows taskbar with a customizable floating dock in 4 styles.",
            FullDescription = "Spawns a borderless Win32/WPF floating dock with Plastic Morphism, Frosted Glass, Split Island, and Industrial Strip themes. Tracks live Windows apps with real icons, pinned quick-launch shortcuts, live clock & volume scroll, hover zoom, and safe auto-restoring taskbar hiding.",
            Category = ModCategory.Taskbar,
            Tags = ["taskbar", "dock", "floating", "macos", "island", "custom", "launcher"],
            ThumbnailKey = "floating-dock",
            Author = "Kinetix Core",
            Version = "1.0.0",
            Compatibility = "Windows 10 · Windows 11",
            Permissions =
            [
                "Win32: EnumWindows & icon lookup for running apps",
                "WPF Overlay: Borderless topmost dock window",
                "Optional Win32: Hide/restore Shell_TrayWnd (auto-restored on exit)"
            ],
            Changelog =
            [
                "v1.0.0 — Added Floating Dock with 4 live styles (Plastic Morphism, Frosted Glass, Split Island, Industrial Strip), hover zoom, clock/volume, and auto-hide."
            ],
            ConfigSchema =
            [
                new ModConfigField
                {
                    Key = "style",
                    Label = "Dock Style",
                    Description = "Switch visual theme live between Plastic Morphism, Frosted Glass, Split Island, and Industrial Strip.",
                    FieldType = ModConfigFieldType.Choice,
                    DefaultValue = "Plastic Morphism",
                    Choices = ["Plastic Morphism", "Frosted Glass", "Split Island", "Industrial Strip"]
                },
                new ModConfigField
                {
                    Key = "position",
                    Label = "Screen Edge",
                    Description = "Anchor the floating dock to the bottom or top of your primary display.",
                    FieldType = ModConfigFieldType.Choice,
                    DefaultValue = "Bottom",
                    Choices = ["Bottom", "Top"]
                },
                new ModConfigField
                {
                    Key = "iconSize",
                    Label = "Icon Size (px)",
                    Description = "Controls app icon dimensions inside the dock.",
                    FieldType = ModConfigFieldType.Slider,
                    DefaultValue = "38",
                    Min = 28,
                    Max = 52
                },
                new ModConfigField
                {
                    Key = "opacity",
                    Label = "Surface Opacity (%)",
                    Description = "Adjusts dock background transparency.",
                    FieldType = ModConfigFieldType.Slider,
                    DefaultValue = "92",
                    Min = 45,
                    Max = 100
                },
                new ModConfigField
                {
                    Key = "edgeMargin",
                    Label = "Edge Float Margin (px)",
                    Description = "Distance from screen edge or taskbar work area.",
                    FieldType = ModConfigFieldType.Slider,
                    DefaultValue = "12",
                    Min = 4,
                    Max = 28
                },
                new ModConfigField
                {
                    Key = "hoverZoom",
                    Label = "Smooth Hover Zoom",
                    Description = "Magnifies and lifts dock icons when hovered.",
                    FieldType = ModConfigFieldType.Toggle,
                    DefaultValue = "true"
                },
                new ModConfigField
                {
                    Key = "showClock",
                    Label = "Show Clock & Volume Island",
                    Description = "Displays live time and scroll-to-adjust volume control.",
                    FieldType = ModConfigFieldType.Toggle,
                    DefaultValue = "true"
                },
                new ModConfigField
                {
                    Key = "autoHideOnMaximized",
                    Label = "Auto-Hide Over Maximized Apps",
                    Description = "Fades out when another window is maximized unless hovered near edge.",
                    FieldType = ModConfigFieldType.Toggle,
                    DefaultValue = "true"
                },
                new ModConfigField
                {
                    Key = "hideNativeTaskbar",
                    Label = "Hide Default Windows Taskbar",
                    Description = "Temporarily hides Windows taskbar while dock is active (auto-restored on disable/exit).",
                    FieldType = ModConfigFieldType.Toggle,
                    DefaultValue = "false"
                }
            ],
            RequiresLiveLoop = true,
            IsRecommended = true,
            IsTrustedByKinetix = true,
            AddedDateUtc = new DateTime(2026, 12, 04, 18, 0, 0, DateTimeKind.Utc),
            SimulatedSizeBytes = 920_000
        }
    ];

    public IReadOnlyList<ModDefinition> GetAllMods() => Mods;

    public ModDefinition? GetById(string modId) =>
        Mods.FirstOrDefault(m => string.Equals(m.Id, modId, StringComparison.OrdinalIgnoreCase));

    public IReadOnlyList<ModDefinition> QueryMods(string? searchQuery, ModCategory category, ModSortOption sort)
    {
        IEnumerable<ModDefinition> query = Mods;

        if (category != ModCategory.All)
        {
            query = query.Where(m => m.Category == category);
        }

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            var term = searchQuery.Trim();
            query = query.Where(m =>
                m.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                m.ShortDescription.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                m.FullDescription.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                m.Category.ToString().Contains(term, StringComparison.OrdinalIgnoreCase) ||
                m.Tags.Any(t => t.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        query = sort switch
        {
            ModSortOption.Recommended => query.OrderByDescending(m => m.IsRecommended).ThenBy(m => m.Name, StringComparer.OrdinalIgnoreCase),
            ModSortOption.RecentlyAdded => query.OrderByDescending(m => m.AddedDateUtc).ThenBy(m => m.Name, StringComparer.OrdinalIgnoreCase),
            ModSortOption.NameAscending => query.OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase),
            ModSortOption.NameDescending => query.OrderByDescending(m => m.Name, StringComparer.OrdinalIgnoreCase),
            _ => query
        };

        return query.ToList();
    }
}
