using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;
using Kinetix.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kinetix.Tests;

internal sealed class TempTestDb : IDisposable
{
    private readonly string _tempDir;
    public string DbPath { get; }
    public string SessionFilePath { get; }
    public string LogsDir { get; }
    public IDbContextFactory<KinetixDbContext> Factory { get; }

    public TempTestDb()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"kinetix-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        DbPath = Path.Combine(_tempDir, "test.db");
        SessionFilePath = Path.Combine(_tempDir, "session.dat");
        LogsDir = Path.Combine(_tempDir, "logs");

        var options = new DbContextOptionsBuilder<KinetixDbContext>()
            .UseSqlite($"Data Source={DbPath}")
            .Options;

        Factory = new SimpleFactory(options);
        using var db = Factory.CreateDbContext();
        db.Database.EnsureCreated();
    }

    public void Dispose()
    {
        try
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, recursive: true);
        }
        catch
        {

        }
    }

    private sealed class SimpleFactory(DbContextOptions<KinetixDbContext> options) : IDbContextFactory<KinetixDbContext>
    {
        public KinetixDbContext CreateDbContext() => new(options);
    }
}

internal sealed class TestNotificationService : INotificationService
{
    public List<ToastNotification> Captured { get; } = [];
    public IReadOnlyList<ToastNotification> ActiveToasts => Captured;
    public event EventHandler? ToastsChanged;

    public void Show(string title, string message, ToastSeverity severity = ToastSeverity.Info)
    {
        Captured.Add(new ToastNotification { Title = title, Message = message, Severity = severity });
        ToastsChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Dismiss(Guid id)
    {
        Captured.RemoveAll(t => t.Id == id);
        ToastsChanged?.Invoke(this, EventArgs.Empty);
    }
}

internal sealed class StubSystemInfoService : ISystemInfoService
{
    public Task<SystemInfoSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(new SystemInfoSnapshot
        {
            OsName = "Windows 10 Pro",
            OsEdition = "22H2",
            OsBuild = "Build 19045",
            CpuName = "Test CPU",
            CpuUsagePercent = 12.5,
            RamTotalGb = 16.0,
            RamUsedGb = 6.4,
            RamUsagePercent = 40.0,
            StorageSummary = "120 GB free of 500 GB (C:)",
            StorageUsedPercent = 76.0,
            GpuName = "Test GPU"
        });
}

internal sealed class InMemoryRegistryAdapter : IRegistryAdapter
{
    public bool FailWrites { get; set; }
    public Dictionary<(string Path, string Name), (string Kind, object Value)> Values { get; } = [];
    public int BroadcastCount { get; private set; }

    public (bool Exists, string ValueKind, object? Value) ReadCurrentUserValue(string relativeSubKeyPath, string valueName)
    {
        return Values.TryGetValue((relativeSubKeyPath, valueName), out var entry)
            ? (true, entry.Kind, entry.Value)
            : (false, "DWord", null);
    }

    public void WriteCurrentUserValue(string relativeSubKeyPath, string valueName, string valueKind, object value)
    {
        if (FailWrites) throw new IOException("Registry write failed");
        Values[(relativeSubKeyPath, valueName)] = (valueKind, value);
    }

    public void DeleteCurrentUserValue(string relativeSubKeyPath, string valueName)
    {
        Values.Remove((relativeSubKeyPath, valueName));
    }

    public void BroadcastSettingChange(string area = "Environment")
    {
        BroadcastCount++;
    }
}

internal sealed class FakeTaskbarCompositionAdapter : ITaskbarCompositionAdapter
{
    public bool IsActive { get; private set; }
    public string? LastStyle { get; private set; }
    public int LastOpacity { get; private set; }
    public int RestoreCount { get; private set; }

    public bool ApplyTaskbarStyle(string style, int opacityPercent)
    {
        IsActive = true;
        LastStyle = style;
        LastOpacity = opacityPercent;
        return true;
    }

    public void RestoreDefaultTaskbar()
    {
        IsActive = false;
        RestoreCount++;
    }
}

internal sealed class FakeFloatingDockAdapter : IFloatingDockAdapter
{
    public bool IsActive { get; private set; }
    public FloatingDockOptions? LastOptions { get; private set; }
    public int ApplyCount { get; private set; }
    public int StopCount { get; private set; }

    public void Apply(FloatingDockOptions options)
    {
        IsActive = true;
        LastOptions = options;
        ApplyCount++;
    }

    public void Stop()
    {
        IsActive = false;
        StopCount++;
    }
}
