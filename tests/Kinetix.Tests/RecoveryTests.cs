using Kinetix.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Kinetix.Tests;

public class RecoveryTests
{
    [Fact]
    public async Task FailedRestorePreservesEnabledModAndBackupForRetry()
    {
        using var database = new TempTestDb();
        var catalog = new Tier1ModCatalogService();
        var registry = new InMemoryRegistryAdapter();
        const string path = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
        registry.Values[(path, "ShowSecondsInSystemClock")] = ("DWord", 0);
        var runtime = new Tier1ModRuntimeService(database.Factory, catalog, registry,
            new FakeTaskbarCompositionAdapter(), NullLogger<Tier1ModRuntimeService>.Instance);
        var installed = new InstalledModService(database.Factory, catalog, runtime,
            NullLogger<InstalledModService>.Instance);
        var mod = catalog.GetById("taskbar-clock-seconds")!;
        await installed.MarkInstalledAsync(mod, true);
        registry.FailWrites = true;

        Assert.False(await installed.SetEnabledAsync(mod.Id, false));
        Assert.False(await installed.RemoveModAsync(mod.Id));
        await runtime.RevertAllModsForSafeModeAsync();
        Assert.True((await installed.GetByModIdAsync(mod.Id))!.IsEnabled);
        await using var db = database.Factory.CreateDbContext();
        Assert.True(await db.ModBackups.AnyAsync(b => b.ModId == mod.Id));

        registry.FailWrites = false;
        Assert.True(await installed.SetEnabledAsync(mod.Id, false));
        Assert.Equal(0, registry.Values[(path, "ShowSecondsInSystemClock")].Value);
        Assert.False(await db.ModBackups.AnyAsync(b => b.ModId == mod.Id));
    }
}
