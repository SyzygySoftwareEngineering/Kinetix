using Kinetix.Core.Interfaces;
using Kinetix.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Kinetix.Infrastructure.Services;

public sealed class ModReportService(
    IDbContextFactory<KinetixDbContext> dbFactory,
    ISessionService sessionService,
    ILogger<ModReportService> logger) : IModReportService
{
    public async Task<(bool Succeeded, string? ErrorMessage)> SubmitReportAsync(
        string modId,
        string reason,
        string details,
        CancellationToken cancellationToken = default)
    {
        var sess = sessionService.CurrentSession;
        if (sess is null || sess.IsGuest || sess.UserId == Guid.Empty)
            return (false, "Guests cannot submit mod reports. Sign in with GitHub or a local account to report a mod.");

        if (string.IsNullOrWhiteSpace(reason))
            return (false, "Select a reason for reporting this mod.");

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
        db.ModReports.Add(new ModReportEntity
        {
            Id = Guid.NewGuid(),
            ModId = modId,
            ReporterUserId = sess.UserId,
            ReporterName = sess.DisplayName,
            Reason = reason.Trim(),
            Details = (details ?? string.Empty).Trim(),
            CreatedAtUtc = DateTime.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        logger.LogInformation("Mod report submitted for {ModId} by user {UserId} ({Reason}).", modId, sess.UserId, reason);
        return (true, null);
    }
}
