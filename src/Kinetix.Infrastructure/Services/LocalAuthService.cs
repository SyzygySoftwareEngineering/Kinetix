using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;
using Kinetix.Core.Validation;
using Kinetix.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Kinetix.Infrastructure.Services;

public sealed class LocalAuthService(
    IDbContextFactory<KinetixDbContext> dbFactory,
    IPasswordHasher passwordHasher,
    ISessionService sessionService,
    ILogger<LocalAuthService> logger) : IAuthService
{
    public async Task<AuthResult> RegisterAsync(
        string displayName,
        string email,
        string password,
        string confirmPassword,
        CancellationToken cancellationToken = default)
    {
        var validationError = AuthValidator.ValidateRegistration(displayName, email, password, confirmPassword);
        if (validationError is not null)
            return AuthResult.Failure(validationError);

        string trimmedEmail = email.Trim();
        string normalizedEmail = trimmedEmail.ToUpperInvariant();
        string trimmedDisplayName = displayName.Trim();

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
        bool exists = await db.UserAccounts
            .AnyAsync(x => x.EmailNormalized == normalizedEmail, cancellationToken)
            .ConfigureAwait(false);

        if (exists)
        {
            logger.LogInformation("Registration rejected due to duplicate email.");
            return AuthResult.Failure("An account with this email address already exists.");
        }

        string passwordHash = await Task.Run(() => passwordHasher.HashPassword(password), cancellationToken)
            .ConfigureAwait(false);

        var entity = new UserAccountEntity
        {
            Id = Guid.NewGuid(),
            DisplayName = trimmedDisplayName,
            Email = trimmedEmail,
            EmailNormalized = normalizedEmail,
            PasswordHash = passwordHash,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.UserAccounts.Add(entity);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        var account = new UserAccount
        {
            Id = entity.Id,
            DisplayName = entity.DisplayName,
            Email = entity.Email,
            CreatedAtUtc = entity.CreatedAtUtc
        };

        var session = await sessionService.CreateSessionAsync(account, cancellationToken).ConfigureAwait(false);
        logger.LogInformation("Registered local development account {UserId}.", account.Id);
        return AuthResult.Success(session);
    }

    public async Task<AuthResult> LoginAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        var validationError = AuthValidator.ValidateLogin(email, password);
        if (validationError is not null)
            return AuthResult.Failure(validationError);

        string normalizedEmail = email.Trim().ToUpperInvariant();

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
        var entity = await db.UserAccounts
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.EmailNormalized == normalizedEmail, cancellationToken)
            .ConfigureAwait(false);

        if (entity is null)
        {
            logger.LogInformation("Login failed: account not found.");
            return AuthResult.Failure("Invalid email address or password.");
        }

        bool valid = await Task.Run(() => passwordHasher.VerifyPassword(password, entity.PasswordHash), cancellationToken)
            .ConfigureAwait(false);

        if (!valid)
        {
            logger.LogWarning("Login failed due to invalid credentials for account {UserId}.", entity.Id);
            return AuthResult.Failure("Invalid email address or password.");
        }

        var account = new UserAccount
        {
            Id = entity.Id,
            DisplayName = entity.DisplayName,
            Email = entity.Email,
            CreatedAtUtc = entity.CreatedAtUtc
        };

        var session = await sessionService.CreateSessionAsync(account, cancellationToken).ConfigureAwait(false);
        logger.LogInformation("User {UserId} signed in locally.", account.Id);
        return AuthResult.Success(session);
    }

    public Task<UserSession> ContinueAsGuestAsync(CancellationToken cancellationToken = default)
    {
        var guest = sessionService.StartGuestSession();
        logger.LogInformation("User entered Kinetix as Guest.");
        return Task.FromResult(guest);
    }

    public Task<UserSession?> TryRestoreSessionAsync(CancellationToken cancellationToken = default)
        => sessionService.RestoreSessionAsync(cancellationToken);

    public async Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        await sessionService.ClearSessionAsync(cancellationToken).ConfigureAwait(false);
        logger.LogInformation("User signed out of local session.");
    }
}
