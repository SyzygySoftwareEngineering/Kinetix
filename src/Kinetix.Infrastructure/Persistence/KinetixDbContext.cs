using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Kinetix.Infrastructure.Persistence;

public sealed class UserAccountEntity
{
    [Key]
    public Guid Id { get; set; }

    [Required, MaxLength(80)]
    public string DisplayName { get; set; } = string.Empty;

    [Required, MaxLength(256)]
    public string EmailNormalized { get; set; } = string.Empty;

    [Required, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }
}

public sealed class UserSessionEntity
{
    [Key]
    public Guid SessionId { get; set; }

    public Guid UserId { get; set; }

    [Required, MaxLength(128)]
    public string TokenHashSha256 { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public bool IsRevoked { get; set; }

    [MaxLength(30)]
    public string Provider { get; set; } = "Local";
}

public sealed class InstalledModEntity
{
    [Key, MaxLength(100)]
    public string ModId { get; set; } = string.Empty;

    [Required, MaxLength(40)]
    public string InstalledVersion { get; set; } = string.Empty;

    public bool IsEnabled { get; set; }
    public bool HasBeenEnabledOnce { get; set; }
    public DateTime InstalledAtUtc { get; set; }
    public DateTime LastUpdatedAtUtc { get; set; }

    [MaxLength(200)]
    public string LastActionText { get; set; } = string.Empty;

    public string CustomConfigJson { get; set; } = "{}";
}

public sealed class AppSettingEntity
{
    [Key, MaxLength(100)]
    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;
    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class DownloadHistoryEntity
{
    [Key]
    public Guid TaskId { get; set; }

    [Required, MaxLength(100)]
    public string ModId { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string ModName { get; set; } = string.Empty;

    [Required, MaxLength(40)]
    public string Version { get; set; } = string.Empty;

    [Required, MaxLength(40)]
    public string Status { get; set; } = string.Empty;

    public DateTime TimestampUtc { get; set; }
}

public sealed class ModRatingEntity
{
    [Key]
    public Guid Id { get; set; }

    [Required, MaxLength(100)]
    public string ModId { get; set; } = string.Empty;

    public Guid UserId { get; set; }
    public int Stars { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class ModBackupEntity
{
    [Key]
    public Guid Id { get; set; }

    [Required, MaxLength(100)]
    public string ModId { get; set; } = string.Empty;

    [Required, MaxLength(260)]
    public string RegistryPath { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string ValueName { get; set; } = string.Empty;

    public bool ExistedOriginally { get; set; }

    [Required, MaxLength(40)]
    public string ValueKind { get; set; } = "DWord";

    public string? OriginalValueJson { get; set; }
    public DateTime CapturedAtUtc { get; set; }
}

public sealed class ModReportEntity
{
    [Key]
    public Guid Id { get; set; }

    [Required, MaxLength(100)]
    public string ModId { get; set; } = string.Empty;

    public Guid ReporterUserId { get; set; }

    [Required, MaxLength(80)]
    public string ReporterName { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string Reason { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Details { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }
}

public sealed class KinetixDbContext(DbContextOptions<KinetixDbContext> options) : DbContext(options)
{
    public DbSet<UserAccountEntity> UserAccounts => Set<UserAccountEntity>();
    public DbSet<UserSessionEntity> UserSessions => Set<UserSessionEntity>();
    public DbSet<InstalledModEntity> InstalledMods => Set<InstalledModEntity>();
    public DbSet<AppSettingEntity> AppSettings => Set<AppSettingEntity>();
    public DbSet<DownloadHistoryEntity> DownloadHistory => Set<DownloadHistoryEntity>();
    public DbSet<ModRatingEntity> ModRatings => Set<ModRatingEntity>();
    public DbSet<ModBackupEntity> ModBackups => Set<ModBackupEntity>();
    public DbSet<ModReportEntity> ModReports => Set<ModReportEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserAccountEntity>()
            .HasIndex(x => x.EmailNormalized)
            .IsUnique();

        modelBuilder.Entity<UserSessionEntity>()
            .HasIndex(x => x.TokenHashSha256);

        modelBuilder.Entity<UserSessionEntity>()
            .HasIndex(x => x.UserId);

        modelBuilder.Entity<ModRatingEntity>()
            .HasIndex(x => new { x.ModId, x.UserId })
            .IsUnique();

        modelBuilder.Entity<ModBackupEntity>()
            .HasIndex(x => new { x.ModId, x.RegistryPath, x.ValueName })
            .IsUnique();
    }
}

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(
        IDbContextFactory<KinetixDbContext> dbContextFactory,
        CancellationToken cancellationToken = default)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
        await db.Database.EnsureCreatedAsync(cancellationToken).ConfigureAwait(false);

        await db.Database.ExecuteSqlRawAsync(
            """
            CREATE TABLE IF NOT EXISTS "ModRatings" (
                "Id" TEXT NOT NULL CONSTRAINT "PK_ModRatings" PRIMARY KEY,
                "ModId" TEXT NOT NULL,
                "UserId" TEXT NOT NULL,
                "Stars" INTEGER NOT NULL,
                "UpdatedAtUtc" TEXT NOT NULL
            );
            """, cancellationToken).ConfigureAwait(false);

        await db.Database.ExecuteSqlRawAsync(
            """
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_ModRatings_ModId_UserId" ON "ModRatings" ("ModId", "UserId");
            """, cancellationToken).ConfigureAwait(false);

        await db.Database.ExecuteSqlRawAsync(
            """
            CREATE TABLE IF NOT EXISTS "ModBackups" (
                "Id" TEXT NOT NULL CONSTRAINT "PK_ModBackups" PRIMARY KEY,
                "ModId" TEXT NOT NULL,
                "RegistryPath" TEXT NOT NULL,
                "ValueName" TEXT NOT NULL,
                "ExistedOriginally" INTEGER NOT NULL,
                "ValueKind" TEXT NOT NULL,
                "OriginalValueJson" TEXT NULL,
                "CapturedAtUtc" TEXT NOT NULL
            );
            """, cancellationToken).ConfigureAwait(false);

        await db.Database.ExecuteSqlRawAsync(
            """
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_ModBackups_ModId_RegistryPath_ValueName" ON "ModBackups" ("ModId", "RegistryPath", "ValueName");
            """, cancellationToken).ConfigureAwait(false);

        await db.Database.ExecuteSqlRawAsync(
            """
            CREATE TABLE IF NOT EXISTS "ModReports" (
                "Id" TEXT NOT NULL CONSTRAINT "PK_ModReports" PRIMARY KEY,
                "ModId" TEXT NOT NULL,
                "ReporterUserId" TEXT NOT NULL,
                "ReporterName" TEXT NOT NULL,
                "Reason" TEXT NOT NULL,
                "Details" TEXT NOT NULL,
                "CreatedAtUtc" TEXT NOT NULL
            );
            """, cancellationToken).ConfigureAwait(false);

        await EnsureColumnAsync(db, "InstalledMods", "HasBeenEnabledOnce", """ALTER TABLE "InstalledMods" ADD COLUMN "HasBeenEnabledOnce" INTEGER NOT NULL DEFAULT 1;""", cancellationToken).ConfigureAwait(false);
        await EnsureColumnAsync(db, "UserSessions", "Provider", """ALTER TABLE "UserSessions" ADD COLUMN "Provider" TEXT NOT NULL DEFAULT 'Local';""", cancellationToken).ConfigureAwait(false);
    }

    private static async Task EnsureColumnAsync(
        KinetixDbContext db,
        string tableName,
        string columnName,
        string alterSql,
        CancellationToken cancellationToken)
    {
        var conn = db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open)
            await conn.OpenAsync(cancellationToken).ConfigureAwait(false);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = $"PRAGMA table_info('{tableName}');";
        bool exists = false;
        await using (var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
        {
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                if (string.Equals(reader["name"]?.ToString(), columnName, StringComparison.OrdinalIgnoreCase))
                {
                    exists = true;
                    break;
                }
            }
        }

        if (!exists)
        {
            await db.Database.ExecuteSqlRawAsync(alterSql, cancellationToken).ConfigureAwait(false);
        }
    }
}
