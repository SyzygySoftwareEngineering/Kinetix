using System.Text.Json;
using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;
using Kinetix.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Kinetix.Infrastructure.Services;

public sealed class Tier1ModRuntimeService(
    IDbContextFactory<KinetixDbContext> dbFactory,
    IModCatalogService catalogService,
    IRegistryAdapter registryAdapter,
    ITaskbarCompositionAdapter taskbarAdapter,
    ILogger<Tier1ModRuntimeService> logger,
    IFloatingDockAdapter? dockAdapter = null) : IModRuntimeService
{
    private const string explorerAdvPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    private const string contentDelivPath = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
    private const string dwmRegPath = @"Software\Microsoft\Windows\DWM";
    private const string personalizeRegPath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    private CancellationTokenSource? loopCts;
    private Task? loopTsk;
    private string curStyle = "Clear";
    private int curOpac = 25;
    private readonly object syncLock = new();

    public async Task<ModExecutionResult> ApplyModAsync(
        ModDefinition mod,
        string configJson,
        CancellationToken cancellationToken = default)
    {
        var confg = ParseConfig(mod, configJson);
        var changes = new List<(string Path, string Name, bool Exists, string Kind, object? Value)>();
        async Task WriteAsync(string id, string path, string name, string kind, object value, CancellationToken token)
        {
            var before = registryAdapter.ReadCurrentUserValue(path, name);
            changes.Add((path, name, before.Exists, before.ValueKind, before.Value));
            await WriteWithBackupAsync(id, path, name, kind, value, token).ConfigureAwait(false);
        }


        try
        {
            switch (mod.Id)
            {
                case "transparent-taskbar":
                    string stl = confg.GetValueOrDefault("style", "Clear");
                    int opac = int.TryParse(confg.GetValueOrDefault("opacity", "25"), out var op) ? Math.Clamp(op, 0, 100) : 25;
                    StartTaskbarLiveLoop(stl, opac);
                    logger.LogInformation("Applied Transparent Taskbar ({Style}, {Opacity}%).", stl, opac);
                    return ModExecutionResult.Ok($"Taskbar set to {stl} ({opac}%).");

                case "taskbar-clock-seconds":
                    bool showSec = ParseBool(confg.GetValueOrDefault("showSeconds", "true"), true);
                    await WriteAsync(mod.Id, explorerAdvPath, "ShowSecondsInSystemClock", "DWord", showSec ? 1 : 0, cancellationToken).ConfigureAwait(false);
                    registryAdapter.BroadcastSettingChange("TraySettings");
                    return ModExecutionResult.Ok($"Taskbar clock seconds {(showSec ? "enabled" : "disabled")}.");

                case "explorer-developer-tweaks":
                    bool extOn = ParseBool(confg.GetValueOrDefault("showExtensions", "true"), true);
                    bool hidOn = ParseBool(confg.GetValueOrDefault("showHiddenFiles", "true"), true);
                    bool pcOn = ParseBool(confg.GetValueOrDefault("openToThisPc", "true"), true);

                    await WriteAsync(mod.Id, explorerAdvPath, "HideFileExt", "DWord", extOn ? 0 : 1, cancellationToken).ConfigureAwait(false);
                    await WriteAsync(mod.Id, explorerAdvPath, "Hidden", "DWord", hidOn ? 1 : 2, cancellationToken).ConfigureAwait(false);
                    await WriteAsync(mod.Id, explorerAdvPath, "LaunchTo", "DWord", pcOn ? 1 : 2, cancellationToken).ConfigureAwait(false);
                    registryAdapter.BroadcastSettingChange("ShellState");
                    return ModExecutionResult.Ok("File Explorer developer tweaks applied.", requiresExplorerNotice: true);

                case "disable-windows-tips":
                    bool tipsOff = ParseBool(confg.GetValueOrDefault("disableTips", "true"), true);
                    bool startOff = ParseBool(confg.GetValueOrDefault("disableStartSuggestions", "true"), true);
                    bool spotOff = ParseBool(confg.GetValueOrDefault("disableSpotlightNudges", "true"), true);

                    await WriteAsync(mod.Id, contentDelivPath, "SoftLandingEnabled", "DWord", tipsOff ? 0 : 1, cancellationToken).ConfigureAwait(false);
                    await WriteAsync(mod.Id, contentDelivPath, "SystemPaneSuggestionsEnabled", "DWord", startOff ? 0 : 1, cancellationToken).ConfigureAwait(false);
                    await WriteAsync(mod.Id, contentDelivPath, "SubscribedContent-338389Enabled", "DWord", spotOff ? 0 : 1, cancellationToken).ConfigureAwait(false);
                    await WriteAsync(mod.Id, contentDelivPath, "SubscribedContent-310093Enabled", "DWord", spotOff ? 0 : 1, cancellationToken).ConfigureAwait(false);
                    return ModExecutionResult.Ok("Windows tips & suggestion flags updated.");

                case "titlebar-accent-color":
                    bool ttlAcc = ParseBool(confg.GetValueOrDefault("accentOnTitleBars", "true"), true);
                    bool barAcc = ParseBool(confg.GetValueOrDefault("accentOnTaskbar", "false"), false);

                    await WriteAsync(mod.Id, dwmRegPath, "ColorPrevalence", "DWord", ttlAcc ? 1 : 0, cancellationToken).ConfigureAwait(false);
                    await WriteAsync(mod.Id, personalizeRegPath, "ColorPrevalence", "DWord", barAcc ? 1 : 0, cancellationToken).ConfigureAwait(false);
                    registryAdapter.BroadcastSettingChange("ImmersiveColorSet");
                    return ModExecutionResult.Ok("DWM title bar accent updated.");

                case "floating-dock":
                    var dockOpts = new FloatingDockOptions
                    {
                        Style = confg.GetValueOrDefault("style", "Plastic Morphism"),
                        Position = confg.GetValueOrDefault("position", "Bottom"),
                        IconSize = int.TryParse(confg.GetValueOrDefault("iconSize", "38"), out var icSz) ? Math.Clamp(icSz, 28, 52) : 38,
                        OpacityPercent = int.TryParse(confg.GetValueOrDefault("opacity", "92"), out var opPct) ? Math.Clamp(opPct, 45, 100) : 92,
                        EdgeMargin = int.TryParse(confg.GetValueOrDefault("edgeMargin", "12"), out var edMr) ? Math.Clamp(edMr, 4, 28) : 12,
                        HoverZoom = ParseBool(confg.GetValueOrDefault("hoverZoom", "true"), true),
                        ShowClock = ParseBool(confg.GetValueOrDefault("showClock", "true"), true),
                        AutoHideOnMaximized = ParseBool(confg.GetValueOrDefault("autoHideOnMaximized", "true"), true),
                        HideNativeTaskbar = ParseBool(confg.GetValueOrDefault("hideNativeTaskbar", "false"), false)
                    };
                    if (dockAdapter is null) return ModExecutionResult.Fail("Floating Dock is unavailable.");
                    dockAdapter.Apply(dockOpts);
                    logger.LogInformation("Applied Floating Dock ({Style}, {Position}).", dockOpts.Style, dockOpts.Position);
                    return ModExecutionResult.Ok($"Floating Dock active ({dockOpts.Style} · {dockOpts.Position}).");

                default:
                    return ModExecutionResult.Fail($"Unknown mod runtime id '{mod.Id}'.");
            }
        }
        catch (Exception ex)
        {
            foreach (var change in changes.AsEnumerable().Reverse())
            {
                try
                {
                    if (change.Exists && change.Value is not null)
                        registryAdapter.WriteCurrentUserValue(change.Path, change.Name, change.Kind, change.Value);
                    else
                        registryAdapter.DeleteCurrentUserValue(change.Path, change.Name);
                }
                catch (Exception rollbackError)
                {
                    logger.LogError(rollbackError, "Rollback failed for {ModId}; saved recovery data retained.", mod.Id);
                }
            }
            logger.LogError(ex, "Failed to apply Tier 1 mod {ModId}.", mod.Id);
            return ModExecutionResult.Fail($"Failed to apply {mod.Name}: {ex.Message}");
        }
    }

    public async Task<ModExecutionResult> RevertModAsync(string modId, CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.Equals(modId, "transparent-taskbar", StringComparison.OrdinalIgnoreCase))
            {
                StopTaskbarLiveLoop();
                taskbarAdapter.RestoreDefaultTaskbar();
                logger.LogInformation("Reverted Transparent Taskbar to Windows default.");
                return ModExecutionResult.Ok("Restored default Windows taskbar.");
            }

            if (string.Equals(modId, "floating-dock", StringComparison.OrdinalIgnoreCase))
            {
                dockAdapter?.Stop();
                logger.LogInformation("Stopped Floating Dock and restored Windows taskbar.");
                return ModExecutionResult.Ok("Floating Dock closed and Windows taskbar restored.");
            }

            await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
            var backups = await db.ModBackups
                .Where(b => b.ModId == modId)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            foreach (var backup in backups)
            {
                if (!backup.ExistedOriginally)
                {
                    registryAdapter.DeleteCurrentUserValue(backup.RegistryPath, backup.ValueName);
                }
                else
                {
                    object? restoredVal = DeserializeBackupValue(backup.ValueKind, backup.OriginalValueJson);
                    if (restoredVal is null)
                        return ModExecutionResult.Fail("The saved Windows setting could not be read. Recovery data has been retained.");
                    if (restoredVal is not null)
                    {
                        registryAdapter.WriteCurrentUserValue(backup.RegistryPath, backup.ValueName, backup.ValueKind, restoredVal);
                    }
                }
            }

            if (backups.Count > 0)
            {
                db.ModBackups.RemoveRange(backups);
                await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                registryAdapter.BroadcastSettingChange("Environment");
            }

            logger.LogInformation("Reverted {Count} registry backup(s) for mod {ModId}.", backups.Count, modId);
            return ModExecutionResult.Ok("Original Windows settings restored.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to revert mod {ModId}.", modId);
            return ModExecutionResult.Fail($"Failed to revert mod: {ex.Message}");
        }
    }

    public async Task StartActiveLiveModsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
        var enabledMods = await db.InstalledMods
            .AsNoTracking()
            .Where(m => m.IsEnabled)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        foreach (var inst in enabledMods)
        {
            var def = catalogService.GetById(inst.ModId);
            if (def is not null && def.RequiresLiveLoop)
            {
                await ApplyModAsync(def, inst.CustomConfigJson, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    public async Task RevertAllModsForSafeModeAsync(CancellationToken cancellationToken = default)
    {
        StopLiveLoops();
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
        var installed = await db.InstalledMods.ToListAsync(cancellationToken).ConfigureAwait(false);

        foreach (var inst in installed)
        {
            var result = await RevertModAsync(inst.ModId, cancellationToken).ConfigureAwait(false);
            if (!result.Succeeded)
            {
                inst.LastActionText = result.Message;
                continue;
            }
            inst.IsEnabled = false;
            inst.LastUpdatedAtUtc = DateTime.UtcNow;
            inst.LastActionText = "Reverted by Safe Mode";
        }

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        logger.LogWarning("Safe Mode reverted {Count} mod(s).", installed.Count);
    }

    public void StopLiveLoops()
    {
        StopTaskbarLiveLoop();
        taskbarAdapter.RestoreDefaultTaskbar();
        dockAdapter?.Stop();
    }

    private async Task WriteWithBackupAsync(
        string modId,
        string registryPath,
        string valueName,
        string valueKind,
        object newValue,
        CancellationToken cancellationToken)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
        bool bckupExists = await db.ModBackups
            .AnyAsync(b => b.ModId == modId && b.RegistryPath == registryPath && b.ValueName == valueName, cancellationToken)
            .ConfigureAwait(false);

        if (!bckupExists)
        {
            var curReg = registryAdapter.ReadCurrentUserValue(registryPath, valueName);
            db.ModBackups.Add(new ModBackupEntity
            {
                Id = Guid.NewGuid(),
                ModId = modId,
                RegistryPath = registryPath,
                ValueName = valueName,
                ExistedOriginally = curReg.Exists,
                ValueKind = curReg.ValueKind,
                OriginalValueJson = curReg.Exists ? JsonSerializer.Serialize(curReg.Value) : null,
                CapturedAtUtc = DateTime.UtcNow
            });
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        registryAdapter.WriteCurrentUserValue(registryPath, valueName, valueKind, newValue);
    }

    private void StartTaskbarLiveLoop(string style, int opacity)
    {
        lock (syncLock)
        {
            curStyle = style;
            curOpac = opacity;
            taskbarAdapter.ApplyTaskbarStyle(style, opacity);

            if (loopCts is not null && !loopCts.IsCancellationRequested)
                return;

            loopCts = new CancellationTokenSource();
            var tok = loopCts.Token;
            loopTsk = Task.Run(async () =>
            {
                using var tmr = new PeriodicTimer(TimeSpan.FromMilliseconds(250));
                try
                {
                    while (await tmr.WaitForNextTickAsync(tok).ConfigureAwait(false))
                    {
                        taskbarAdapter.ApplyTaskbarStyle(curStyle, curOpac);
                    }
                }
                catch (OperationCanceledException)
                {
                }
            }, tok);
        }
    }

    private void StopTaskbarLiveLoop()
    {
        lock (syncLock)
        {
            if (loopCts is not null)
            {
                loopCts.Cancel();
                loopCts.Dispose();
                loopCts = null;
                loopTsk = null;
            }
        }
    }

    public static string BuildDefaultConfigJson(ModDefinition mod)
    {
        var dict = mod.ConfigSchema.ToDictionary(f => f.Key, f => f.DefaultValue);
        return JsonSerializer.Serialize(dict);
    }

    public static Dictionary<string, string> ParseConfig(ModDefinition mod, string? configJson)
    {
        var result = mod.ConfigSchema.ToDictionary(f => f.Key, f => f.DefaultValue, StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(configJson))
            return result;

        try
        {
            using var doc = JsonDocument.Parse(configJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                return result;

            foreach (var prop in doc.RootElement.EnumerateObject())
            {
                result[prop.Name] = prop.Value.ValueKind switch
                {
                    JsonValueKind.True => "true",
                    JsonValueKind.False => "false",
                    JsonValueKind.Number => prop.Value.GetRawText(),
                    JsonValueKind.String => prop.Value.GetString() ?? string.Empty,
                    _ => prop.Value.GetRawText()
                };
            }
        }
        catch
        {

        }

        return result;
    }

    private static bool ParseBool(string raw, bool fallback)
    {
        if (bool.TryParse(raw, out bool b)) return b;
        if (raw == "1") return true;
        if (raw == "0") return false;
        return fallback;
    }

    private static object? DeserializeBackupValue(string kind, string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try
        {
            if (string.Equals(kind, "DWord", StringComparison.OrdinalIgnoreCase))
                return JsonSerializer.Deserialize<int>(json);
            return JsonSerializer.Deserialize<string>(json);
        }
        catch
        {
            return null;
        }
    }
}
