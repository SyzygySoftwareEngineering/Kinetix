using CommunityToolkit.Mvvm.ComponentModel;
using Kinetix.App.Helpers;
using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;
using Kinetix.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Kinetix.App.Features.Startup;

public partial class SplashViewModel(
    IDbContextFactory<KinetixDbContext> dbFactory,
    ISettingsService settingsService,
    IModCatalogService modCatalogService,
    IInstalledModService installedModService,
    IModRuntimeService modRuntimeService,
    IAuthService authService,
    IUpdateService updateService,
    INotificationService notificationService,
    ILogger<SplashViewModel> logger) : ObservableObject
{
    [ObservableProperty]
    private double _progressFraction;

    [ObservableProperty]
    private string _statusText = "Loading configuration...";

    public async Task<UserSession?> RunInitializationAsync(bool isSafeMode = false, CancellationToken cancellationToken = default)
    {
        try
        {
            StatusText = "Opening local database...";
            ProgressFraction = 0.2;
            await DatabaseInitializer.InitializeAsync(dbFactory, cancellationToken);
            await Task.Delay(140, cancellationToken);

            StatusText = "Loading preferences...";
            ProgressFraction = 0.42;
            var settings = await settingsService.LoadAsync(cancellationToken);
            MotionBehavior.IsReducedMotion = settings.ReduceMotion;
            await Task.Delay(120, cancellationToken);

            StatusText = isSafeMode ? "Safe Mode: reverting active mods..." : "Starting active Tier 1 mods...";
            ProgressFraction = 0.65;
            _ = modCatalogService.GetAllMods();
            _ = await installedModService.GetInstalledModsAsync(cancellationToken);
            if (isSafeMode)
            {
                await modRuntimeService.RevertAllModsForSafeModeAsync(cancellationToken);
                notificationService.Show("Safe Mode active", "Recovery attempted. Check installed mods for any settings that could not be restored.", ToastSeverity.Warning);
            }
            else
            {
                await modRuntimeService.StartActiveLiveModsAsync(cancellationToken);
            }
            await Task.Delay(120, cancellationToken);

            StatusText = "Checking session...";
            ProgressFraction = 0.85;
            var session = await authService.TryRestoreSessionAsync(cancellationToken);
            await Task.Delay(110, cancellationToken);

            StatusText = "Checking update metadata...";
            ProgressFraction = 1.0;
            if (settings.AutoCheckUpdates)
            {
                await updateService.CheckForUpdatesAsync(cancellationToken);
            }
            await Task.Delay(140, cancellationToken);

            return session;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during startup initialization.");
            StatusText = "Recovered with fallback startup state.";
            ProgressFraction = 1.0;
            return null;
        }
    }
}
