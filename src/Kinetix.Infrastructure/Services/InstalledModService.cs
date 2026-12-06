using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;
using Kinetix.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Kinetix.Infrastructure.Services;

public sealed class InstalledModService(
    IDbContextFactory<KinetixDbContext> dbFactory,
    IModCatalogService catalogService,
    IModRuntimeService runtimeService,
    ILogger<InstalledModService> logger) : IInstalledModService
{
    private readonly SemaphoreSlim operationGate = new(1, 1);
    public event EventHandler? InstalledModsChanged;

    public async Task<IReadOnlyList<InstalledMod>> GetInstalledModsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
        var rows = await db.InstalledMods
            .AsNoTracking()
            .OrderByDescending(x => x.LastUpdatedAtUtc)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var validRows = new List<InstalledMod>();
        var staleIds = new List<string>();
        foreach (var row in rows)
        {
            if (catalogService.GetById(row.ModId) is null)
                staleIds.Add(row.ModId);
            else
                validRows.Add(Map(row));
        }

        return validRows;
    }

    public async Task<InstalledMod?> GetByModIdAsync(string modId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
        var row = await db.InstalledMods
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ModId == modId, cancellationToken)
            .ConfigureAwait(false);

        return row is null ? null : Map(row);
    }

    private async Task<InstalledMod> MarkInstalledAsyncCore(ModDefinition mod, bool enabled = true, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
        var now = DateTime.UtcNow;

        var existing = await db.InstalledMods.FirstOrDefaultAsync(x => x.ModId == mod.Id, cancellationToken)
            .ConfigureAwait(false);

        string configJson = existing?.CustomConfigJson ?? Tier1ModRuntimeService.BuildDefaultConfigJson(mod);

        string actionText = enabled ? "Active on Windows" : "Installed (disabled)";
        if (enabled)
        {
            var exec = await runtimeService.ApplyModAsync(mod, configJson, cancellationToken).ConfigureAwait(false);
            if (!exec.Succeeded)
            {
                enabled = false;
                actionText = exec.Message;
            }
            else
            {
                actionText = exec.Message;
            }
        }

        if (existing is null)
        {
            existing = new InstalledModEntity
            {
                ModId = mod.Id,
                InstalledVersion = mod.Version,
                IsEnabled = enabled,
                HasBeenEnabledOnce = enabled,
                InstalledAtUtc = now,
                LastUpdatedAtUtc = now,
                LastActionText = actionText,
                CustomConfigJson = configJson
            };
            db.InstalledMods.Add(existing);
        }
        else
        {
            existing.InstalledVersion = mod.Version;
            existing.IsEnabled = enabled;
            existing.HasBeenEnabledOnce = existing.HasBeenEnabledOnce || enabled;
            existing.LastUpdatedAtUtc = now;
            existing.LastActionText = actionText;
            existing.CustomConfigJson = configJson;
        }

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        logger.LogInformation("Tier 1 mod {ModId} installed (Enabled={Enabled}).", mod.Id, enabled);
        InstalledModsChanged?.Invoke(this, EventArgs.Empty);
        return Map(existing);
    }

    private async Task<bool> SetEnabledAsyncCore(string modId, bool isEnabled, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
        var row = await db.InstalledMods.FirstOrDefaultAsync(x => x.ModId == modId, cancellationToken)
            .ConfigureAwait(false);

        if (row is null)
            return false;

        var def = catalogService.GetById(modId);
        if (def is not null)
        {
            var exec = isEnabled
                ? await runtimeService.ApplyModAsync(def, row.CustomConfigJson, cancellationToken).ConfigureAwait(false)
                : await runtimeService.RevertModAsync(modId, cancellationToken).ConfigureAwait(false);

            row.LastActionText = exec.Message;
            if (!exec.Succeeded)
                return false;
        }
        else
        {
            row.LastActionText = isEnabled ? "Mod enabled" : "Mod disabled";
        }

        row.IsEnabled = isEnabled;
        if (isEnabled)
            row.HasBeenEnabledOnce = true;
        row.LastUpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        logger.LogInformation("Mod {ModId} toggled (Enabled={Enabled}).", modId, isEnabled);
        InstalledModsChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private async Task<bool> SaveConfigAsyncCore(string modId, string configJson, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
        var row = await db.InstalledMods.FirstOrDefaultAsync(x => x.ModId == modId, cancellationToken)
            .ConfigureAwait(false);

        if (row is null)
            return false;

        row.CustomConfigJson = string.IsNullOrWhiteSpace(configJson) ? "{}" : configJson;
        row.LastUpdatedAtUtc = DateTime.UtcNow;
        row.LastActionText = "Configuration saved";

        if (row.IsEnabled)
        {
            var def = catalogService.GetById(modId);
            if (def is not null)
            {
                var exec = await runtimeService.ApplyModAsync(def, row.CustomConfigJson, cancellationToken).ConfigureAwait(false);
                row.LastActionText = exec.Message;
                if (!exec.Succeeded) return false;
            }
        }

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        InstalledModsChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private async Task<bool> RemoveModAsyncCore(string modId, CancellationToken cancellationToken = default)
    {
        var result = await runtimeService.RevertModAsync(modId, cancellationToken).ConfigureAwait(false);
        if (!result.Succeeded) return false;

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
        var row = await db.InstalledMods.FirstOrDefaultAsync(x => x.ModId == modId, cancellationToken)
            .ConfigureAwait(false);

        if (row is null)
            return false;

        db.InstalledMods.Remove(row);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        logger.LogInformation("Mod {ModId} reverted and removed.", modId);
        InstalledModsChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public async Task<InstalledMod> MarkInstalledAsync(ModDefinition mod, bool enabled = true, CancellationToken cancellationToken = default)
    {
        await operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try { return await MarkInstalledAsyncCore(mod, enabled, cancellationToken).ConfigureAwait(false); }
        finally { operationGate.Release(); }
    }

    public async Task<bool> SetEnabledAsync(string modId, bool isEnabled, CancellationToken cancellationToken = default)
    {
        await operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try { return await SetEnabledAsyncCore(modId, isEnabled, cancellationToken).ConfigureAwait(false); }
        finally { operationGate.Release(); }
    }

    public async Task<bool> SaveConfigAsync(string modId, string configJson, CancellationToken cancellationToken = default)
    {
        await operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try { return await SaveConfigAsyncCore(modId, configJson, cancellationToken).ConfigureAwait(false); }
        finally { operationGate.Release(); }
    }

    public async Task<bool> RemoveModAsync(string modId, CancellationToken cancellationToken = default)
    {
        await operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try { return await RemoveModAsyncCore(modId, cancellationToken).ConfigureAwait(false); }
        finally { operationGate.Release(); }
    }

    private static InstalledMod Map(InstalledModEntity entity) => new()
    {
        ModId = entity.ModId,
        InstalledVersion = entity.InstalledVersion,
        IsEnabled = entity.IsEnabled,
        HasBeenEnabledOnce = entity.HasBeenEnabledOnce,
        InstalledAtUtc = entity.InstalledAtUtc,
        LastUpdatedAtUtc = entity.LastUpdatedAtUtc,
        LastActionText = entity.LastActionText,
        CustomConfigJson = entity.CustomConfigJson,
        IsSimulated = false
    };
}
