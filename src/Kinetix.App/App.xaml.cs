using System.IO;
using System.Windows;
using System.Windows.Input;
using Kinetix.App.Features.About;
using Kinetix.App.Features.Auth;
using Kinetix.App.Features.Dock;
using Kinetix.App.Features.Gallery;
using Kinetix.App.Features.InstalledMods;
using Kinetix.App.Features.Overview;
using Kinetix.App.Features.Settings;
using Kinetix.App.Features.Shell;
using Kinetix.App.Features.Startup;
using Kinetix.App.Features.Updates;
using Kinetix.App.Services;
using Kinetix.App.ViewModels;
using Kinetix.Core.Interfaces;
using Kinetix.Infrastructure.Persistence;
using Kinetix.Infrastructure.Security;
using Kinetix.Infrastructure.Services;
using Kinetix.Infrastructure.Windows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace Kinetix.App;

public partial class App : Application
{
    private IHost? appHost;
    private System.Threading.Mutex? instanceMutex;
    public static bool IsSafeModeLaunch { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        instanceMutex = new System.Threading.Mutex(true, "Local\\Kinetix.Desktop", out var firstInstance);
        if (!firstInstance)
        {
            MessageBox.Show("Kinetix is already running. Open its existing window to continue.", "Kinetix");
            Shutdown();
            return;
        }

        IsSafeModeLaunch = e.Args.Any(a => string.Equals(a, "--safe-mode", StringComparison.OrdinalIgnoreCase))
                           || Keyboard.IsKeyDown(Key.LeftShift)
                           || Keyboard.IsKeyDown(Key.RightShift);

        var datDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Kinetix");
        var logDir = Path.Combine(datDir, "logs");
        Directory.CreateDirectory(logDir);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(
                Path.Combine(logDir, "kinetix-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7)
            .CreateLogger();

        DispatcherUnhandledException += (_, args) =>
        {
            Log.Error(args.Exception, "Unhandled WPF dispatcher exception.");
        };

        var dbFile = Path.Combine(datDir, "kinetix.db");

        appHost = Host.CreateDefaultBuilder()
            .UseSerilog()
            .ConfigureServices((_, services) =>
            {
                services.AddDbContextFactory<KinetixDbContext>(options =>
                    options.UseSqlite($"Data Source={dbFile}"));

                services.AddSingleton<IPasswordHasher, Argon2PasswordHasher>();
                services.AddSingleton<ISessionService, DpapiSessionService>();
                services.AddSingleton<IAuthService, LocalAuthService>();
                services.AddSingleton<IGitHubAuthService, GitHubDeviceAuthService>();
                services.AddSingleton<IModCatalogService, Tier1ModCatalogService>();
                services.AddSingleton<IRegistryAdapter, WindowsRegistryAdapter>();
                services.AddSingleton<ITaskbarCompositionAdapter, WindowsTaskbarCompositionAdapter>();
                services.AddSingleton<IFloatingDockAdapter, FloatingDockService>();
                services.AddSingleton<IModRuntimeService, Tier1ModRuntimeService>();
                services.AddSingleton<IInstalledModService, InstalledModService>();
                services.AddSingleton<IModRatingService, ModRatingService>();
                services.AddSingleton<IModReportService, ModReportService>();
                services.AddSingleton<ISystemInfoService, WindowsSystemInfoService>();
                services.AddSingleton<ISettingsService, SettingsService>();
                services.AddSingleton<IDownloadQueueService, SimulatedDownloadQueueService>();
                services.AddSingleton<IUpdateFeedProvider, UnconfiguredUpdateFeedProvider>();
                services.AddSingleton<IUpdateService, UpdateService>();

                services.AddSingleton<INotificationService, NotificationService>();
                services.AddSingleton<INavigationService, NavigationService>();
                services.AddSingleton<IMotionService, MotionService>();

                services.AddSingleton<SplashViewModel>();
                services.AddSingleton<AuthViewModel>();
                services.AddSingleton<OverviewViewModel>();
                services.AddSingleton<GalleryViewModel>();
                services.AddSingleton<ModDetailViewModel>();
                services.AddSingleton<InstalledModsViewModel>();
                services.AddSingleton<UpdatesViewModel>();
                services.AddSingleton<UpdateRestartViewModel>();
                services.AddSingleton<SettingsViewModel>();
                services.AddSingleton<AboutViewModel>();
                services.AddSingleton<MainShellViewModel>();
                services.AddSingleton<MainWindowViewModel>();

                services.AddSingleton<MainWindow>();
            })
            .Build();

        appHost.Start();
        Log.Information("Kinetix v0.1-beta starting up (SafeMode={SafeMode}).", IsSafeModeLaunch);

        var mw = appHost.Services.GetRequiredService<MainWindow>();
        mw.Show();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (appHost is not null)
        {
            appHost.Services.GetService<IModRuntimeService>()?.StopLiveLoops();
            await appHost.StopAsync(TimeSpan.FromSeconds(2));
            appHost.Dispose();
        }
        instanceMutex?.Dispose();
        Log.CloseAndFlush();
        base.OnExit(e);
    }
}
