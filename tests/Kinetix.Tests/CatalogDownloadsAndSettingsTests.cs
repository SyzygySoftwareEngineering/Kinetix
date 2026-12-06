using Kinetix.Core.Models;
using Kinetix.Core.Validation;
using Kinetix.Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Kinetix.Tests;

public class CatalogDownloadsAndSettingsTests
{
    [Fact]
    public void CatalogService_QueriesSearchCategoryAndSort()
    {
        var catalog = new Tier1ModCatalogService();
        Assert.Equal(6, catalog.GetAllMods().Count);

        var taskbarOnly = catalog.QueryMods(null, ModCategory.Taskbar, ModSortOption.NameAscending);
        Assert.Equal(3, taskbarOnly.Count);
        Assert.All(taskbarOnly, m => Assert.Equal(ModCategory.Taskbar, m.Category));
        Assert.Contains(taskbarOnly, m => m.Id == "floating-dock");

        var search = catalog.QueryMods("extensions", ModCategory.All, ModSortOption.Recommended);
        Assert.Contains(search, m => m.Id == "explorer-developer-tweaks");
    }

    [Fact]
    public async Task DownloadQueue_CompletesAndAppliesRealTier1Mod_AndSupportsCancel()
    {
        using var testDb = new TempTestDb();
        var catalog = new Tier1ModCatalogService();
        var notifications = new TestNotificationService();
        var reg = new InMemoryRegistryAdapter();
        var taskbar = new FakeTaskbarCompositionAdapter();
        var runtime = new Tier1ModRuntimeService(testDb.Factory, catalog, reg, taskbar, NullLogger<Tier1ModRuntimeService>.Instance);
        var installedSvc = new InstalledModService(testDb.Factory, catalog, runtime, NullLogger<InstalledModService>.Instance);
        var settingsSvc = new SettingsService(testDb.Factory, new StubSystemInfoService(), installedSvc, NullLogger<SettingsService>.Instance, testDb.LogsDir);
        await settingsSvc.LoadAsync();

        var queue = new SimulatedDownloadQueueService(
            testDb.Factory,
            installedSvc,
            settingsSvc,
            notifications,
            NullLogger<SimulatedDownloadQueueService>.Instance,
            tickDelayMs: 10);

        var mod1 = catalog.GetById("transparent-taskbar")!;
        await queue.EnqueueInstallAsync(mod1);

        for (int i = 0; i < 40; i++)
        {
            if (await installedSvc.GetByModIdAsync(mod1.Id) is not null)
                break;
            await Task.Delay(25);
        }

        var installed = await installedSvc.GetByModIdAsync(mod1.Id);
        Assert.NotNull(installed);
        Assert.True(installed!.IsEnabled);
        Assert.True(taskbar.IsActive);

        Assert.True(await installedSvc.SetEnabledAsync(mod1.Id, false));
        var toggled = await installedSvc.GetByModIdAsync(mod1.Id);
        Assert.False(toggled!.IsEnabled);
        Assert.False(taskbar.IsActive);

        Assert.True(await installedSvc.RemoveModAsync(mod1.Id));
        Assert.Null(await installedSvc.GetByModIdAsync(mod1.Id));

        var slowQueue = new SimulatedDownloadQueueService(
            testDb.Factory,
            installedSvc,
            settingsSvc,
            notifications,
            NullLogger<SimulatedDownloadQueueService>.Instance,
            tickDelayMs: 120);

        var mod2 = catalog.GetById("taskbar-clock-seconds")!;
        var t2 = await slowQueue.EnqueueInstallAsync(mod2);
        await Task.Delay(40);
        Assert.True(await slowQueue.CancelDownloadAsync(t2.TaskId));
        await Task.Delay(50);

        Assert.Null(await installedSvc.GetByModIdAsync(mod2.Id));
    }

    [Fact]
    public async Task UpdateService_HidesWhenUpToDate_AndVerifiesMockPackageWhenAvailable()
    {
        using var testDb = new TempTestDb();
        var catalog = new Tier1ModCatalogService();
        var notifications = new TestNotificationService();
        var runtime = new Tier1ModRuntimeService(testDb.Factory, catalog, new InMemoryRegistryAdapter(), new FakeTaskbarCompositionAdapter(), NullLogger<Tier1ModRuntimeService>.Instance);
        var installedSvc = new InstalledModService(testDb.Factory, catalog, runtime, NullLogger<InstalledModService>.Instance);
        var settingsSvc = new SettingsService(testDb.Factory, new StubSystemInfoService(), installedSvc, NullLogger<SettingsService>.Instance, testDb.LogsDir);
        await settingsSvc.LoadAsync();

        var provider = new MockUpdateFeedProvider(settingsSvc);
        var updateSvc = new UpdateService(provider, settingsSvc, notifications, NullLogger<UpdateService>.Instance);

        var disabledSettings = settingsSvc.Current.Clone();
        disabledSettings.MockUpdateAvailableForDev = false;
        await settingsSvc.SaveAsync(disabledSettings);

        var upToDate = await updateSvc.CheckForUpdatesAsync();
        Assert.Equal(UpdateState.UpToDate, upToDate.State);
        Assert.False(updateSvc.IsUpdateAvailable);

        var updatedSettings = settingsSvc.Current.Clone();
        updatedSettings.MockUpdateAvailableForDev = true;
        await settingsSvc.SaveAsync(updatedSettings);

        var available = await updateSvc.CheckForUpdatesAsync();
        Assert.Equal(UpdateState.UpdateAvailable, available.State);
        Assert.True(updateSvc.IsUpdateAvailable);

        Assert.True(await updateSvc.DownloadAndVerifyUpdateAsync());
        Assert.True(updateSvc.CurrentUpdate.IsChecksumVerified);

        await updateSvc.ApplySimulatedUpdateAsync();
        Assert.Equal(UpdateState.UpToDate, updateSvc.CurrentUpdate.State);
        Assert.False(updateSvc.IsUpdateAvailable);
    }

    [Fact]
    public async Task SettingsService_PersistsAcrossInstances_AndDiagnosticsExcludeSecrets()
    {
        using var testDb = new TempTestDb();
        var catalog = new Tier1ModCatalogService();
        var runtime = new Tier1ModRuntimeService(testDb.Factory, catalog, new InMemoryRegistryAdapter(), new FakeTaskbarCompositionAdapter(), NullLogger<Tier1ModRuntimeService>.Instance);
        var installedSvc = new InstalledModService(testDb.Factory, catalog, runtime, NullLogger<InstalledModService>.Instance);
        var settingsSvc = new SettingsService(testDb.Factory, new StubSystemInfoService(), installedSvc, NullLogger<SettingsService>.Instance, testDb.LogsDir);

        var loaded = await settingsSvc.LoadAsync();
        loaded.ReduceMotion = true;
        loaded.MaxConcurrentDownloads = 3;
        loaded.ConfirmBeforeModRemoval = false;
        loaded.GitHubOAuthClientId = "Iv1.testclientid";
        await settingsSvc.SaveAsync(loaded);

        var freshSettingsSvc = new SettingsService(testDb.Factory, new StubSystemInfoService(), installedSvc, NullLogger<SettingsService>.Instance, testDb.LogsDir);
        var reloaded = await freshSettingsSvc.LoadAsync();

        Assert.True(reloaded.ReduceMotion);
        Assert.Equal(3, reloaded.MaxConcurrentDownloads);
        Assert.False(reloaded.ConfirmBeforeModRemoval);
        Assert.Equal("Iv1.testclientid", reloaded.GitHubOAuthClientId);

        var diagPath = await freshSettingsSvc.ExportSanitizedDiagnosticsAsync();
        string diagJson = await File.ReadAllTextAsync(diagPath);
        Assert.DoesNotContain("PasswordHash", diagJson);
        Assert.DoesNotContain("TokenHash", diagJson);
        Assert.True(PathValidator.TryValidateLocalDirectoryPath(reloaded.DownloadDirectory, out _));
        Assert.False(PathValidator.TryValidateLocalDirectoryPath("relative/path", out _));
    }
}
