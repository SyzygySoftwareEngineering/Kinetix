namespace Kinetix.Core.Models;

public enum AuthProvider
{
    Local,
    GitHub,
    Guest
}

public sealed class UserAccount
{
    public Guid Id { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
}

public sealed class UserSession
{
    public Guid SessionId { get; init; }
    public Guid UserId { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public bool IsGuest { get; init; }
    public AuthProvider Provider { get; init; } = AuthProvider.Local;
    public string? AvatarUrl { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime ExpiresAtUtc { get; init; }
}

public sealed class GitHubDeviceCodeInfo
{
    public string DeviceCode { get; init; } = string.Empty;
    public string UserCode { get; init; } = string.Empty;
    public string VerificationUri { get; init; } = "https://github.com/login/device";
    public int ExpiresInSeconds { get; init; }
    public int IntervalSeconds { get; init; } = 5;
}

public sealed class AuthResult
{
    public bool Succeeded { get; init; }
    public UserSession? Session { get; init; }
    public string? ErrorMessage { get; init; }

    public static AuthResult Success(UserSession session) => new()
    {
        Succeeded = true,
        Session = session
    };

    public static AuthResult Failure(string errorMessage) => new()
    {
        Succeeded = false,
        ErrorMessage = errorMessage
    };
}
