using System.Security;
using Kinetix.App.Features.Gallery;
using Kinetix.App.Services;
using Kinetix.Core.Models;
using Kinetix.Infrastructure.Security;
using Kinetix.Infrastructure.Services;
using Kinetix.Infrastructure.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Kinetix.Tests;

public class GuestTrustAndRatingsTests
{
    [Fact]
    public async Task ContinueAsGuest_CreatesEphemeralGuestSessionWithoutPersistingToken()
    {
        using var testDb = new TempTestDb();
        var hasher = new Argon2PasswordHasher();
        var sessionSvc = new DpapiSessionService(testDb.Factory, NullLogger<DpapiSessionService>.Instance, testDb.SessionFilePath);
        var auth = new LocalAuthService(testDb.Factory, hasher, sessionSvc, NullLogger<LocalAuthService>.Instance);

        var guest = await auth.ContinueAsGuestAsync();

        Assert.True(guest.IsGuest);
        Assert.Equal("Guest", guest.DisplayName);
        Assert.False(File.Exists(testDb.SessionFilePath));

        await auth.SignOutAsync();
        Assert.Null(sessionSvc.CurrentSession);
    }

    [Fact]
    public void WindowsRegistryAdapter_RejectsNonAllowlistedPaths()
    {
        var adapter = new WindowsRegistryAdapter();
        Assert.Throws<SecurityException>(() =>
            adapter.ReadCurrentUserValue(@"Software\Microsoft\Windows\CurrentVersion\Run", "Evil"));
    }

    [Fact]
    public async Task Tier1ModRuntime_AppliesBackupsAndRevertsOriginalState_AndSafeModeRevertsAll()
    {
        using var testDb = new TempTestDb();
        var catalog = new Tier1ModCatalogService();
        var reg = new InMemoryRegistryAdapter();
        var taskbar = new FakeTaskbarCompositionAdapter();

        const string expPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
        reg.Values[(expPath, "HideFileExt")] = ("DWord", 1);

        var runtime = new Tier1ModRuntimeService(testDb.Factory, catalog, reg, taskbar, NullLogger<Tier1ModRuntimeService>.Instance);
        var installedSvc = new InstalledModService(testDb.Factory, catalog, runtime, NullLogger<InstalledModService>.Instance);

        var clockMod = catalog.GetById("taskbar-clock-seconds")!;
        var explorerMod = catalog.GetById("explorer-developer-tweaks")!;

        await installedSvc.MarkInstalledAsync(clockMod, enabled: true);
        await installedSvc.MarkInstalledAsync(explorerMod, enabled: true);

        Assert.Equal(1, reg.Values[(expPath, "ShowSecondsInSystemClock")].Value);
        Assert.Equal(0, reg.Values[(expPath, "HideFileExt")].Value);

        await installedSvc.SetEnabledAsync(clockMod.Id, false);
        Assert.False(reg.Values.ContainsKey((expPath, "ShowSecondsInSystemClock")));

        await runtime.RevertAllModsForSafeModeAsync();
        Assert.Equal(1, reg.Values[(expPath, "HideFileExt")].Value);
        var all = await installedSvc.GetInstalledModsAsync();
        Assert.All(all, m => Assert.False(m.IsEnabled));
    }

    [Fact]
    public async Task ModRatingAndReportServices_EnforceAccountAndEligibilityRules()
    {
        using var testDb = new TempTestDb();
        var catalog = new Tier1ModCatalogService();
        var mod = catalog.GetById("transparent-taskbar")!;
        var mod2 = catalog.GetById("taskbar-clock-seconds")!;

        var hasher = new Argon2PasswordHasher();
        var sessionSvc = new DpapiSessionService(testDb.Factory, NullLogger<DpapiSessionService>.Instance, testDb.SessionFilePath);
        var auth = new LocalAuthService(testDb.Factory, hasher, sessionSvc, NullLogger<LocalAuthService>.Instance);
        var runtime = new Tier1ModRuntimeService(testDb.Factory, catalog, new InMemoryRegistryAdapter(), new FakeTaskbarCompositionAdapter(), NullLogger<Tier1ModRuntimeService>.Instance);
        var installedSvc = new InstalledModService(testDb.Factory, catalog, runtime, NullLogger<InstalledModService>.Instance);
        var ratingSvc = new ModRatingService(testDb.Factory, sessionSvc, installedSvc, NullLogger<ModRatingService>.Instance);
        var reportSvc = new ModReportService(testDb.Factory, sessionSvc, NullLogger<ModReportService>.Instance);

        await auth.ContinueAsGuestAsync();
        await installedSvc.MarkInstalledAsync(mod, enabled: true);
        Assert.False((await ratingSvc.SubmitRatingAsync(mod.Id, 5)).Succeeded);
        Assert.False((await reportSvc.SubmitReportAsync(mod.Id, "Broken behavior on Windows", "Details")).Succeeded);

        await auth.SignOutAsync();
        var reg1 = await auth.RegisterAsync("Alice", "alice@kinetix.local", "Password123!", "Password123!");
        Assert.True(reg1.Succeeded);

        await installedSvc.MarkInstalledAsync(mod2, enabled: false);
        Assert.False((await ratingSvc.SubmitRatingAsync(mod2.Id, 4)).Succeeded);

        await installedSvc.SetEnabledAsync(mod2.Id, true);
        await installedSvc.SetEnabledAsync(mod2.Id, false);
        Assert.True((await ratingSvc.SubmitRatingAsync(mod2.Id, 4)).Succeeded);
        Assert.True((await reportSvc.SubmitReportAsync(mod2.Id, "Visual glitch or crash", "Test report")).Succeeded);

        await using (var db = await testDb.Factory.CreateDbContextAsync())
        {
            Assert.Equal(1, await db.ModReports.CountAsync());
        }

        await auth.SignOutAsync();
        var reg2 = await auth.RegisterAsync("Bob", "bob@kinetix.local", "Password123!", "Password123!");
        Assert.True(reg2.Succeeded);
        Assert.True((await ratingSvc.SubmitRatingAsync(mod2.Id, 5)).Succeeded);

        var summary = await ratingSvc.GetSummaryAsync(mod2.Id, reg2.Session!.UserId);
        Assert.Equal(2, summary.RatingCount);
        Assert.Equal(4.5, summary.AverageStars);
        Assert.Equal(5, summary.CurrentUserStars);
    }

    [Fact]
    public async Task GalleryViewModel_FiltersByTrustAndInstallStatusAndCountsActiveFilters()
    {
        using var testDb = new TempTestDb();
        var catalog = new Tier1ModCatalogService();
        var notifications = new TestNotificationService();
        var runtime = new Tier1ModRuntimeService(testDb.Factory, catalog, new InMemoryRegistryAdapter(), new FakeTaskbarCompositionAdapter(), NullLogger<Tier1ModRuntimeService>.Instance);
        var installedSvc = new InstalledModService(testDb.Factory, catalog, runtime, NullLogger<InstalledModService>.Instance);
        var settingsSvc = new SettingsService(testDb.Factory, new StubSystemInfoService(), installedSvc, NullLogger<SettingsService>.Instance, testDb.LogsDir);
        await settingsSvc.LoadAsync();

        var sessionSvc = new DpapiSessionService(testDb.Factory, NullLogger<DpapiSessionService>.Instance, testDb.SessionFilePath);
        var ratingSvc = new ModRatingService(testDb.Factory, sessionSvc, installedSvc, NullLogger<ModRatingService>.Instance);
        var queue = new SimulatedDownloadQueueService(testDb.Factory, installedSvc, settingsSvc, notifications, NullLogger<SimulatedDownloadQueueService>.Instance);
        var nav = new NavigationService();

        var trustedMod = catalog.GetById("transparent-taskbar")!;
        await installedSvc.MarkInstalledAsync(trustedMod, enabled: true);

        var vm = new GalleryViewModel(catalog, installedSvc, queue, ratingSvc, sessionSvc, nav, notifications);
        await vm.RefreshAsync();

        Assert.Equal(0, vm.ActiveSearchFilterCount);
        Assert.False(vm.HasActiveSearchFilters);

        vm.SelectedTrustFilter = ModTrustFilter.TrustedOnly;
        vm.SelectedInstallFilter = ModInstallFilter.InstalledOnly;
        Assert.Equal(2, vm.ActiveSearchFilterCount);
        Assert.Single(vm.Mods);
        Assert.Equal("transparent-taskbar", vm.Mods[0].Id);

        vm.ResetFilters();
        Assert.Equal(0, vm.ActiveSearchFilterCount);
        Assert.Equal(catalog.GetAllMods().Count, vm.Mods.Count);
    }

    [Fact]
    public async Task FloatingDockMod_AppliesOptionsLiveOnConfigSave_AndStopsOnDisableAndSafeMode()
    {
        using var testDb = new TempTestDb();
        var catalog = new Tier1ModCatalogService();
        var reg = new InMemoryRegistryAdapter();
        var taskbar = new FakeTaskbarCompositionAdapter();
        var dock = new FakeFloatingDockAdapter();
        var runtime = new Tier1ModRuntimeService(testDb.Factory, catalog, reg, taskbar, NullLogger<Tier1ModRuntimeService>.Instance, dock);
        var installedSvc = new InstalledModService(testDb.Factory, catalog, runtime, NullLogger<InstalledModService>.Instance);

        var dockMod = catalog.GetById("floating-dock")!;
        await installedSvc.MarkInstalledAsync(dockMod, enabled: true);

        Assert.True(dock.IsActive);
        Assert.NotNull(dock.LastOptions);
        Assert.Equal("Plastic Morphism", dock.LastOptions!.Style);
        Assert.Equal("Bottom", dock.LastOptions.Position);
        Assert.False(dock.LastOptions.HideNativeTaskbar);

        string customCfg = """{"style":"Split Island","position":"Top","iconSize":"44","opacity":"80","edgeMargin":"16","hoverZoom":"true","showClock":"true","autoHideOnMaximized":"false","hideNativeTaskbar":"true"}""";
        Assert.True(await installedSvc.SaveConfigAsync(dockMod.Id, customCfg));

        Assert.True(dock.IsActive);
        Assert.Equal("Split Island", dock.LastOptions!.Style);
        Assert.Equal("Top", dock.LastOptions.Position);
        Assert.Equal(44, dock.LastOptions.IconSize);
        Assert.Equal(80, dock.LastOptions.OpacityPercent);
        Assert.True(dock.LastOptions.HideNativeTaskbar);

        Assert.True(await installedSvc.SetEnabledAsync(dockMod.Id, false));
        Assert.False(dock.IsActive);
        Assert.Equal(1, dock.StopCount);

        Assert.True(await installedSvc.SetEnabledAsync(dockMod.Id, true));
        Assert.True(dock.IsActive);

        await runtime.RevertAllModsForSafeModeAsync();
        Assert.False(dock.IsActive);
        Assert.True(dock.StopCount >= 2);
        var updated = await installedSvc.GetByModIdAsync(dockMod.Id);
        Assert.False(updated!.IsEnabled);
    }
}
