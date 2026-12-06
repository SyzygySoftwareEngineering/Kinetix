using System.Security.Cryptography;
using System.Text;
using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;
using Kinetix.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Kinetix.Infrastructure.Security;

public sealed class DpapiSessionService(
    IDbContextFactory<KinetixDbContext> dbFactory,
    ILogger<DpapiSessionService> logger,
    string? sessionFilePath = null) : ISessionService
{
    private readonly string _sessionFilePath = sessionFilePath ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Kinetix",
        "session.dat");

    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("Kinetix.LocalSession.v1");

    public UserSession? CurrentSession { get; private set; }
    public event EventHandler<UserSession?>? SessionChanged;

    public async Task<UserSession> CreateSessionAsync(UserAccount account, CancellationToken cancellationToken = default)
    {
        byte[] rawTokenBytes = RandomNumberGenerator.GetBytes(32);
        string rawToken = Convert.ToBase64String(rawTokenBytes);
        string tokenHash = ComputeSha256Hex(rawToken);

        var now = DateTime.UtcNow;
        var expires = now.AddDays(30);
        var sessionId = Guid.NewGuid();

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
        db.UserSessions.Add(new UserSessionEntity
        {
            SessionId = sessionId,
            UserId = account.Id,
            TokenHashSha256 = tokenHash,
            CreatedAtUtc = now,
            ExpiresAtUtc = expires,
            IsRevoked = false,
            Provider = AuthProvider.Local.ToString()
        });
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        WriteProtectedTokenFile(rawToken);

        var session = new UserSession
        {
            SessionId = sessionId,
            UserId = account.Id,
            DisplayName = account.DisplayName,
            Email = account.Email,
            IsGuest = false,
            Provider = AuthProvider.Local,
            CreatedAtUtc = now,
            ExpiresAtUtc = expires
        };

        CurrentSession = session;
        SessionChanged?.Invoke(this, session);
        logger.LogInformation("Local session created for user {UserId}", account.Id);
        return session;
    }

    public async Task<UserSession> CreateExternalSessionAsync(
        string displayName,
        string emailOrHandle,
        string normalizedIdentityKey,
        AuthProvider provider,
        string externalAccessToken,
        string? avatarUrl = null,
        CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);

        var accountEntity = await db.UserAccounts
            .FirstOrDefaultAsync(x => x.EmailNormalized == normalizedIdentityKey, cancellationToken)
            .ConfigureAwait(false);

        if (accountEntity is null)
        {
            accountEntity = new UserAccountEntity
            {
                Id = Guid.NewGuid(),
                DisplayName = displayName,
                Email = emailOrHandle,
                EmailNormalized = normalizedIdentityKey,
                PasswordHash = "OAUTH_GITHUB_NO_LOCAL_PASSWORD",
                CreatedAtUtc = DateTime.UtcNow
            };
            db.UserAccounts.Add(accountEntity);
        }
        else
        {
            accountEntity.DisplayName = displayName;
            accountEntity.Email = emailOrHandle;
        }

        byte[] rawTokenBytes = RandomNumberGenerator.GetBytes(32);
        string rawSessionToken = Convert.ToBase64String(rawTokenBytes);
        string tokenHash = ComputeSha256Hex(rawSessionToken);
        var now = DateTime.UtcNow;
        var expires = now.AddDays(30);
        var sessionId = Guid.NewGuid();

        db.UserSessions.Add(new UserSessionEntity
        {
            SessionId = sessionId,
            UserId = accountEntity.Id,
            TokenHashSha256 = tokenHash,
            CreatedAtUtc = now,
            ExpiresAtUtc = expires,
            IsRevoked = false,
            Provider = provider.ToString()
        });
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        WriteProtectedTokenFile($"{rawSessionToken}\n{externalAccessToken}");

        var session = new UserSession
        {
            SessionId = sessionId,
            UserId = accountEntity.Id,
            DisplayName = accountEntity.DisplayName,
            Email = accountEntity.Email,
            IsGuest = false,
            Provider = provider,
            AvatarUrl = avatarUrl,
            CreatedAtUtc = now,
            ExpiresAtUtc = expires
        };

        CurrentSession = session;
        SessionChanged?.Invoke(this, session);
        logger.LogInformation("External {Provider} session created for user {UserId}", provider, accountEntity.Id);
        return session;
    }

    public UserSession StartGuestSession()
    {
        var now = DateTime.UtcNow;
        var guest = new UserSession
        {
            SessionId = Guid.NewGuid(),
            UserId = Guid.Empty,
            DisplayName = "Guest",
            Email = "Guest session (local)",
            IsGuest = true,
            Provider = AuthProvider.Guest,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddHours(12)
        };

        CurrentSession = guest;
        SessionChanged?.Invoke(this, guest);
        logger.LogInformation("Started local guest session.");
        return guest;
    }

    public async Task<UserSession?> RestoreSessionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            string? rawPayload = ReadProtectedTokenFile();
            if (string.IsNullOrWhiteSpace(rawPayload))
                return null;

            string rawToken = rawPayload.Split('\n')[0].Trim();
            string tokenHash = ComputeSha256Hex(rawToken);
            await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);

            var sessionEntity = await db.UserSessions
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.TokenHashSha256 == tokenHash && !x.IsRevoked, cancellationToken)
                .ConfigureAwait(false);

            if (sessionEntity is null || sessionEntity.ExpiresAtUtc <= DateTime.UtcNow)
            {
                DeleteTokenFileQuietly();
                return null;
            }

            var account = await db.UserAccounts
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == sessionEntity.UserId, cancellationToken)
                .ConfigureAwait(false);

            if (account is null)
            {
                DeleteTokenFileQuietly();
                return null;
            }

            Enum.TryParse<AuthProvider>(sessionEntity.Provider, out var provider);
            var session = new UserSession
            {
                SessionId = sessionEntity.SessionId,
                UserId = account.Id,
                DisplayName = account.DisplayName,
                Email = account.Email,
                IsGuest = false,
                Provider = provider,
                CreatedAtUtc = sessionEntity.CreatedAtUtc,
                ExpiresAtUtc = sessionEntity.ExpiresAtUtc
            };

            CurrentSession = session;
            SessionChanged?.Invoke(this, session);
            logger.LogInformation("Local session restored for user {UserId}", account.Id);
            return session;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to restore local session cleanly; clearing stale token file.");
            DeleteTokenFileQuietly();
            return null;
        }
    }

    public async Task ClearSessionAsync(CancellationToken cancellationToken = default)
    {
        var current = CurrentSession;
        CurrentSession = null;

        try
        {
            if (current is not null && !current.IsGuest)
            {
                await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
                var entity = await db.UserSessions
                    .FirstOrDefaultAsync(x => x.SessionId == current.SessionId, cancellationToken)
                    .ConfigureAwait(false);
                if (entity is not null)
                {
                    entity.IsRevoked = true;
                    await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not revoke session record in database during sign-out.");
        }
        finally
        {
            DeleteTokenFileQuietly();
            SessionChanged?.Invoke(this, null);
        }
    }

    private void WriteProtectedTokenFile(string rawToken)
    {
        var dir = Path.GetDirectoryName(_sessionFilePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        byte[] plainBytes = Encoding.UTF8.GetBytes(rawToken);
        byte[] protectedBytes = ProtectedData.Protect(plainBytes, Entropy, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(_sessionFilePath, protectedBytes);
    }

    private string? ReadProtectedTokenFile()
    {
        if (!File.Exists(_sessionFilePath))
            return null;

        byte[] protectedBytes = File.ReadAllBytes(_sessionFilePath);
        byte[] plainBytes = ProtectedData.Unprotect(protectedBytes, Entropy, DataProtectionScope.CurrentUser);
        return Encoding.UTF8.GetString(plainBytes);
    }

    private void DeleteTokenFileQuietly()
    {
        try
        {
            if (File.Exists(_sessionFilePath))
                File.Delete(_sessionFilePath);
        }
        catch
        {

        }
    }

    public static string ComputeSha256Hex(string input)
    {
        byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes);
    }
}
