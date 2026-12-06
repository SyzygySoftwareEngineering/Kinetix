using Kinetix.Core.Validation;
using Kinetix.Infrastructure.Security;
using Kinetix.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Kinetix.Tests;

public class AuthAndSecurityTests
{
    [Fact]
    public void AuthValidator_RejectsInvalidRegistrationInputs()
    {
        Assert.NotNull(AuthValidator.ValidateRegistration("", "a@b.com", "password123", "password123"));
        Assert.NotNull(AuthValidator.ValidateRegistration("Ada", "not-an-email", "password123", "password123"));
        Assert.NotNull(AuthValidator.ValidateRegistration("Ada", "ada@example.com", "short", "short"));
        Assert.NotNull(AuthValidator.ValidateRegistration("Ada", "ada@example.com", "password123", "mismatch123"));
        Assert.Null(AuthValidator.ValidateRegistration("Ada Lovelace", "ada@example.com", "password123", "password123"));
    }

    [Fact]
    public void Argon2PasswordHasher_HashesAndVerifiesWithoutPlaintext()
    {
        var hasher = new Argon2PasswordHasher();
        const string secret = "SuperSecret!42";

        string hash = hasher.HashPassword(secret);

        Assert.DoesNotContain(secret, hash);
        Assert.StartsWith("$argon2id$", hash);
        Assert.True(hasher.VerifyPassword(secret, hash));
        Assert.False(hasher.VerifyPassword("WrongPassword", hash));
    }

    [Fact]
    public async Task LocalAuthService_RegisterDuplicateLoginAndRestoreSession()
    {
        using var testDb = new TempTestDb();
        var hasher = new Argon2PasswordHasher();
        var sessionSvc = new DpapiSessionService(testDb.Factory, NullLogger<DpapiSessionService>.Instance, testDb.SessionFilePath);
        var auth = new LocalAuthService(testDb.Factory, hasher, sessionSvc, NullLogger<LocalAuthService>.Instance);

        var reg = await auth.RegisterAsync("Dev User", "dev@kinetix.local", "Password123!", "Password123!");
        Assert.True(reg.Succeeded);
        Assert.NotNull(reg.Session);
        Assert.Equal("dev@kinetix.local", reg.Session!.Email);

        await using (var db = await testDb.Factory.CreateDbContextAsync())
        {
            var row = await db.UserAccounts.SingleAsync();
            Assert.NotEqual("Password123!", row.PasswordHash);
            Assert.StartsWith("$argon2id$", row.PasswordHash);
        }

        var dup = await auth.RegisterAsync("Other", "DEV@KINETIX.LOCAL", "Password123!", "Password123!");
        Assert.False(dup.Succeeded);

        await auth.SignOutAsync();
        Assert.Null(await auth.TryRestoreSessionAsync());

        var badLogin = await auth.LoginAsync("dev@kinetix.local", "WrongPass!");
        Assert.False(badLogin.Succeeded);

        var goodLogin = await auth.LoginAsync("dev@kinetix.local", "Password123!");
        Assert.True(goodLogin.Succeeded);

        var freshSessionSvc = new DpapiSessionService(testDb.Factory, NullLogger<DpapiSessionService>.Instance, testDb.SessionFilePath);
        var restored = await freshSessionSvc.RestoreSessionAsync();
        Assert.NotNull(restored);
        Assert.Equal("Dev User", restored!.DisplayName);
    }
}
