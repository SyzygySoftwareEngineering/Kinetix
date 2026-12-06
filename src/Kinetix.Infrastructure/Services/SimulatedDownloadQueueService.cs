using System.Collections.Concurrent;
using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;
using Kinetix.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Kinetix.Infrastructure.Services;

public sealed class SimulatedDownloadQueueService(
    IDbContextFactory<KinetixDbContext> dbFactory,
    IInstalledModService installedModService,
    ISettingsService settingsService,
    INotificationService notificationService,
    ILogger<SimulatedDownloadQueueService> logger,
    int tickDelayMs = 110) : IDownloadQueueService
{
    private readonly List<DownloadTask> _tasks = [];
    private readonly ConcurrentDictionary<Guid, CancellationTokenSource> _taskTokens = new();
    private readonly SemaphoreSlim _stateLock = new(1, 1);
    private readonly object _listSync = new();
    private int _activeWorkers;

    public event EventHandler? QueueChanged;

    public IReadOnlyList<DownloadTask> GetTasks()
    {
        lock (_listSync)
        {
            return _tasks.Select(CloneTask).ToList();
        }
    }

    public DownloadTask? GetActiveOrLatestTaskForMod(string modId)
    {
        lock (_listSync)
        {
            var active = _tasks.LastOrDefault(t =>
                string.Equals(t.ModId, modId, StringComparison.OrdinalIgnoreCase) &&
                (t.Status == DownloadStatus.Queued || t.Status == DownloadStatus.Downloading));
            if (active is not null)
                return CloneTask(active);

            var latest = _tasks.LastOrDefault(t => string.Equals(t.ModId, modId, StringComparison.OrdinalIgnoreCase));
            return latest is null ? null : CloneTask(latest);
        }
    }

    public async Task<DownloadTask> EnqueueInstallAsync(ModDefinition mod, CancellationToken cancellationToken = default)
    {
        await _stateLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        DownloadTask task;
        try
        {
            lock (_listSync)
            {
                var existing = _tasks.FirstOrDefault(t =>
                    string.Equals(t.ModId, mod.Id, StringComparison.OrdinalIgnoreCase) &&
                    (t.Status == DownloadStatus.Queued || t.Status == DownloadStatus.Downloading));
                if (existing is not null)
                    return CloneTask(existing);

                task = new DownloadTask
                {
                    ModId = mod.Id,
                    ModName = mod.Name,
                    Version = mod.Version,
                    TotalBytes = Math.Max(400_000, mod.SimulatedSizeBytes),
                    DownloadedBytes = 0,
                    Status = DownloadStatus.Queued
                };
                _tasks.Add(task);
            }
        }
        finally
        {
            _stateLock.Release();
        }

        logger.LogInformation("Queued simulated download for {ModId} ({TaskId}).", mod.Id, task.TaskId);
        notificationService.Show("Download queued (simulation)", $"{mod.Name} added to simulated download queue.", ToastSeverity.Info);
        QueueChanged?.Invoke(this, EventArgs.Empty);

        _ = ProcessQueueAsync(mod, task);
        return CloneTask(task);
    }

    public async Task<bool> CancelDownloadAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        DownloadTask? target;
        lock (_listSync)
        {
            target = _tasks.FirstOrDefault(t => t.TaskId == taskId);
        }

        if (target is null)
            return false;

        if (target.Status != DownloadStatus.Queued && target.Status != DownloadStatus.Downloading)
            return false;

        if (_taskTokens.TryGetValue(taskId, out var cts))
        {
            cts.Cancel();
        }

        bool wasQueuedOnly;
        lock (_listSync)
        {
            wasQueuedOnly = target.Status == DownloadStatus.Queued;
            target.Status = DownloadStatus.Cancelled;
            target.CompletedAtUtc = DateTime.UtcNow;
        }

        if (wasQueuedOnly)
        {
            await RecordHistoryAsync(target).ConfigureAwait(false);
        }

        logger.LogInformation("Cancelled simulated download {TaskId} for {ModId}.", taskId, target.ModId);
        notificationService.Show("Download cancelled", $"{target.ModName} download was cancelled.", ToastSeverity.Warning);
        QueueChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public Task ClearCompletedAsync(CancellationToken cancellationToken = default)
    {
        lock (_listSync)
        {
            _tasks.RemoveAll(t =>
                t.Status == DownloadStatus.Completed ||
                t.Status == DownloadStatus.Cancelled ||
                t.Status == DownloadStatus.Failed);
        }

        QueueChanged?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    private async Task ProcessQueueAsync(ModDefinition mod, DownloadTask task)
    {
        var maxConcurrent = Math.Clamp(settingsService.Current.MaxConcurrentDownloads, 1, 4);
        while (Interlocked.CompareExchange(ref _activeWorkers, 0, 0) >= maxConcurrent)
        {
            if (task.Status == DownloadStatus.Cancelled)
                return;
            await Task.Delay(80).ConfigureAwait(false);
        }

        if (task.Status == DownloadStatus.Cancelled)
            return;

        Interlocked.Increment(ref _activeWorkers);
        var cts = new CancellationTokenSource();
        _taskTokens[task.TaskId] = cts;

        try
        {
            lock (_listSync)
            {
                if (task.Status == DownloadStatus.Cancelled)
                    return;
                task.Status = DownloadStatus.Downloading;
            }
            QueueChanged?.Invoke(this, EventArgs.Empty);

            const int steps = 20;
            long stepBytes = Math.Max(1, task.TotalBytes / steps);

            for (int i = 1; i <= steps; i++)
            {
                cts.Token.ThrowIfCancellationRequested();
                await Task.Delay(tickDelayMs, cts.Token).ConfigureAwait(false);

                lock (_listSync)
                {
                    if (task.Status == DownloadStatus.Cancelled)
                        return;
                    task.DownloadedBytes = i == steps ? task.TotalBytes : Math.Min(task.TotalBytes, stepBytes * i);
                }
                QueueChanged?.Invoke(this, EventArgs.Empty);
            }

            await installedModService.MarkInstalledAsync(mod, enabled: true).ConfigureAwait(false);

            lock (_listSync)
            {
                task.Status = DownloadStatus.Completed;
                task.DownloadedBytes = task.TotalBytes;
                task.CompletedAtUtc = DateTime.UtcNow;
            }

            await RecordHistoryAsync(task).ConfigureAwait(false);
            logger.LogInformation("Mod package staged and applied for {ModId}.", mod.Id);
            notificationService.Show("Mod installed & active", $"{mod.Name} is now active on Windows.", ToastSeverity.Success);
            QueueChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (OperationCanceledException)
        {
            lock (_listSync)
            {
                task.Status = DownloadStatus.Cancelled;
                task.CompletedAtUtc = DateTime.UtcNow;
            }
            await RecordHistoryAsync(task).ConfigureAwait(false);
            QueueChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Simulated download failed for {ModId}.", mod.Id);
            lock (_listSync)
            {
                task.Status = DownloadStatus.Failed;
                task.ErrorMessage = "Simulated download interrupted.";
                task.CompletedAtUtc = DateTime.UtcNow;
            }
            await RecordHistoryAsync(task).ConfigureAwait(false);
            notificationService.Show("Download failed", $"{mod.Name}: simulated download failed.", ToastSeverity.Error);
            QueueChanged?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            _taskTokens.TryRemove(task.TaskId, out _);
            cts.Dispose();
            Interlocked.Decrement(ref _activeWorkers);
        }
    }

    private async Task RecordHistoryAsync(DownloadTask task)
    {
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync().ConfigureAwait(false);
            db.DownloadHistory.Add(new DownloadHistoryEntity
            {
                TaskId = task.TaskId,
                ModId = task.ModId,
                ModName = task.ModName,
                Version = task.Version,
                Status = task.Status.ToString(),
                TimestampUtc = DateTime.UtcNow
            });
            await db.SaveChangesAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not record download history row for {ModId}.", task.ModId);
        }
    }

    private static DownloadTask CloneTask(DownloadTask source) => new()
    {
        TaskId = source.TaskId,
        ModId = source.ModId,
        ModName = source.ModName,
        Version = source.Version,
        TotalBytes = source.TotalBytes,
        DownloadedBytes = source.DownloadedBytes,
        Status = source.Status,
        ErrorMessage = source.ErrorMessage,
        CreatedAtUtc = source.CreatedAtUtc,
        CompletedAtUtc = source.CompletedAtUtc
    };
}
