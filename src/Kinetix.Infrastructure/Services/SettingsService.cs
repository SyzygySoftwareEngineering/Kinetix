using System.Text.Json;
using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;
using Kinetix.Core.Validation;
using Kinetix.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Kinetix.Infrastructure.Services;

public sealed class SettingsService(
    IDbContextFactory<KinetixDbContext> dbFactory,
    ISystemInfoService systemInfoService,
    IInstalledModService installedModService,
    ILogger<SettingsService> logger,
    string? logsDirectoryPath = null) : ISettingsService
{
    private const string SettingsKey = "AppSettingsJson";
    private const string SchemaVersionKey = "SettingsSchemaVersion";
    private const string CurrentSchemaVersion = "2";

    private readonly string _logsDirectoryPath = logsDirectoryPath ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Kinetix",
        "logs");

    public event EventHandler<AppSettings>? SettingsChanged;
    public AppSettings Current { get; private set; } = new();

    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
            var row = await db.AppSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Key == SettingsKey, cancellationToken)
                .ConfigureAwait(false);

            if (row is not null && !string.IsNullOrWhiteSpace(row.Value))
            {
                var loaded = JsonSerializer.Deserialize<AppSettings>(row.Value);
                if (loaded is not null)
                {
                    if (!PathValidator.TryValidateLocalDirectoryPath(loaded.DownloadDirectory, out _))
                        loaded.DownloadDirectory = new AppSettings().DownloadDirectory;

                    loaded.MaxConcurrentDownloads = Math.Clamp(loaded.MaxConcurrentDownloads, 1, 4);

                    var schemaRow = await db.AppSettings
                        .FirstOrDefaultAsync(x => x.Key == SchemaVersionKey, cancellationToken)
                        .ConfigureAwait(false);
                    if (schemaRow is null || schemaRow.Value != CurrentSchemaVersion)
                    {
                        loaded.MockUpdateAvailableForDev = true;
                        Current = loaded;
                        await SaveAsync(loaded, cancellationToken).ConfigureAwait(false);
                        return Current.Clone();
                    }

                    Current = loaded;
                    SettingsChanged?.Invoke(this, Current.Clone());
                    return Current.Clone();
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to load settings from SQLite; falling back to defaults.");
        }

        Current = new AppSettings();
        SettingsChanged?.Invoke(this, Current.Clone());
        return Current.Clone();
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (!PathValidator.TryValidateLocalDirectoryPath(settings.DownloadDirectory, out var pathError))
            throw new ArgumentException(pathError ?? "Invalid download directory.", nameof(settings));

        var sanitized = settings.Clone();
        sanitized.MaxConcurrentDownloads = Math.Clamp(sanitized.MaxConcurrentDownloads, 1, 4);

        string json = JsonSerializer.Serialize(sanitized);

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
        var existing = await db.AppSettings.FirstOrDefaultAsync(x => x.Key == SettingsKey, cancellationToken)
            .ConfigureAwait(false);

        if (existing is null)
        {
            db.AppSettings.Add(new AppSettingEntity
            {
                Key = SettingsKey,
                Value = json,
                UpdatedAtUtc = DateTime.UtcNow
            });
        }
        else
        {
            existing.Value = json;
            existing.UpdatedAtUtc = DateTime.UtcNow;
        }

        var schema = await db.AppSettings.FirstOrDefaultAsync(x => x.Key == SchemaVersionKey, cancellationToken)
            .ConfigureAwait(false);
        if (schema is null)
        {
            db.AppSettings.Add(new AppSettingEntity
            {
                Key = SchemaVersionKey,
                Value = CurrentSchemaVersion,
                UpdatedAtUtc = DateTime.UtcNow
            });
        }
        else
        {
            schema.Value = CurrentSchemaVersion;
            schema.UpdatedAtUtc = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        Current = sanitized;
        SettingsChanged?.Invoke(this, Current.Clone());
        logger.LogInformation("Application settings saved.");
    }

    public async Task<AppSettings> ResetToDefaultsAsync(CancellationToken cancellationToken = default)
    {
        var defaults = new AppSettings();
        await SaveAsync(defaults, cancellationToken).ConfigureAwait(false);
        return defaults.Clone();
    }

    public string GetLogsDirectoryPath()
    {
        Directory.CreateDirectory(_logsDirectoryPath);
        return _logsDirectoryPath;
    }

    public async Task<string> ExportSanitizedDiagnosticsAsync(CancellationToken cancellationToken = default)
    {
        var sys = await systemInfoService.GetSnapshotAsync(cancellationToken).ConfigureAwait(false);
        var installed = await installedModService.GetInstalledModsAsync(cancellationToken).ConfigureAwait(false);

        var payload = new
        {
            GeneratedAtUtc = DateTime.UtcNow,
            AppVersion = UpdateService.CurrentAppVersion,
            DotNetRuntime = Environment.Version.ToString(),
            System = new
            {
                sys.OsName,
                sys.OsEdition,
                sys.OsBuild,
                sys.CpuName,
                sys.RamTotalGb,
                sys.StorageSummary,
                sys.GpuName
            },
            Preferences = new
            {
                Current.LaunchOnStartup,
                Current.ConfirmBeforeModRemoval,
                Current.AutoCheckUpdates,
                Current.MaxConcurrentDownloads,
                Current.CompactMode,
                Current.ReduceMotion
            },
            SimulatedInstalledModIds = installed.Select(m => new { m.ModId, m.InstalledVersion, m.IsEnabled }).ToList(),
            Note = "Sanitized diagnostics: excludes account emails, password hashes, and session tokens."
        };

        var exportDir = GetLogsDirectoryPath();
        var filePath = Path.Combine(exportDir, $"kinetix-diagnostics-{DateTime.UtcNow:yyyyMMdd-HHmmss}.json");
        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(filePath, json, cancellationToken).ConfigureAwait(false);
        logger.LogInformation("Sanitized diagnostics exported to {FilePath}.", filePath);
        return filePath;
    }
}
