using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;
using Kinetix.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Kinetix.Infrastructure.Services;

public sealed class ModRatingService(
    IDbContextFactory<KinetixDbContext> dbFactory,
    ISessionService sessionService,
    IInstalledModService installedModService,
    ILogger<ModRatingService> logger) : IModRatingService
{
    public event EventHandler? RatingsChanged;

    public async Task<ModRatingSummary> GetSummaryAsync(
        string modId,
        Guid? currentUserId,
        CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
        var rows = await db.ModRatings
            .AsNoTracking()
            .Where(r => r.ModId == modId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (rows.Count == 0)
        {
            return new ModRatingSummary { ModId = modId };
        }

        double avg = Math.Round(rows.Average(r => r.Stars), 1);
        int? userStars = currentUserId is Guid uid && uid != Guid.Empty
            ? rows.FirstOrDefault(r => r.UserId == uid)?.Stars
            : null;

        return new ModRatingSummary
        {
            ModId = modId,
            AverageStars = avg,
            RatingCount = rows.Count,
            CurrentUserStars = userStars
        };
    }

    public async Task<IReadOnlyDictionary<string, ModRatingSummary>> GetAllSummariesAsync(
        Guid? currentUserId,
        CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
        var all = await db.ModRatings
            .AsNoTracking()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var result = new Dictionary<string, ModRatingSummary>(StringComparer.OrdinalIgnoreCase);
        foreach (var group in all.GroupBy(r => r.ModId, StringComparer.OrdinalIgnoreCase))
        {
            int? userStars = currentUserId is Guid uid && uid != Guid.Empty
                ? group.FirstOrDefault(r => r.UserId == uid)?.Stars
                : null;

            result[group.Key] = new ModRatingSummary
            {
                ModId = group.Key,
                AverageStars = Math.Round(group.Average(r => r.Stars), 1),
                RatingCount = group.Count(),
                CurrentUserStars = userStars
            };
        }

        return result;
    }

    public async Task<(bool Succeeded, string? ErrorMessage)> SubmitRatingAsync(
        string modId,
        int stars,
        CancellationToken cancellationToken = default)
    {
        var sess = sessionService.CurrentSession;
        if (sess is null || sess.IsGuest || sess.UserId == Guid.Empty)
            return (false, "Guests cannot rate mods. Sign in with a local account to submit a rating.");

        if (stars < 1 || stars > 5)
            return (false, "Rating must be between 1 and 5 stars.");

        var currMod = await installedModService.GetByModIdAsync(modId, cancellationToken).ConfigureAwait(false);
        if (currMod is null || !currMod.HasBeenEnabledOnce)
            return (false, "Install and enable this mod at least once before rating it.");

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
        var prev = await db.ModRatings
            .FirstOrDefaultAsync(r => r.ModId == modId && r.UserId == sess.UserId, cancellationToken)
            .ConfigureAwait(false);

        if (prev is null)
        {
            db.ModRatings.Add(new ModRatingEntity
            {
                Id = Guid.NewGuid(),
                ModId = modId,
                UserId = sess.UserId,
                Stars = stars,
                UpdatedAtUtc = DateTime.UtcNow
            });
        }
        else
        {
            prev.Stars = stars;
            prev.UpdatedAtUtc = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        logger.LogInformation("User {UserId} rated mod {ModId} with {Stars} stars.", sess.UserId, modId, stars);
        RatingsChanged?.Invoke(this, EventArgs.Empty);
        return (true, null);
    }
}
