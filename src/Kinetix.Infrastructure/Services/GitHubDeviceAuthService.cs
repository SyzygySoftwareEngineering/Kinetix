using System.Net.Http.Headers;
using System.Text.Json;
using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;
using Microsoft.Extensions.Logging;

namespace Kinetix.Infrastructure.Services;

public sealed class GitHubDeviceAuthService(
    ISessionService sessionService,
    ILogger<GitHubDeviceAuthService> logger,
    HttpClient? httpClient = null) : IGitHubAuthService
{
    private readonly HttpClient _http = httpClient ?? CreateDefaultHttpClient();

    private static HttpClient CreateDefaultHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Kinetix/0.1-beta");
        return client;
    }

    public async Task<(bool Succeeded, GitHubDeviceCodeInfo? CodeInfo, string? ErrorMessage)> StartDeviceFlowAsync(
        string clientId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(clientId))
            return (false, null, "Enter a GitHub OAuth App Client ID (with Device Flow enabled) to sign in with GitHub.");

        try
        {
            using var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = clientId.Trim(),
                ["scope"] = "read:user"
            });

            using var resp = await _http.PostAsync("https://github.com/login/device/code", content, cancellationToken)
                .ConfigureAwait(false);
            string respTxt = await resp.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

            if (!resp.IsSuccessStatusCode)
            {
                logger.LogWarning("GitHub device code request failed with status {StatusCode}.", (int)resp.StatusCode);
                return (false, null, $"GitHub rejected device login request ({(int)resp.StatusCode}). Verify your OAuth Client ID has Device Flow enabled.");
            }

            using var doc = JsonDocument.Parse(respTxt);
            var root = doc.RootElement;
            if (root.TryGetProperty("error", out var errProp))
            {
                string desc = root.TryGetProperty("error_description", out var d) ? d.GetString() ?? "GitHub error" : errProp.GetString() ?? "GitHub error";
                return (false, null, desc);
            }

            var info = new GitHubDeviceCodeInfo
            {
                DeviceCode = root.GetProperty("device_code").GetString() ?? string.Empty,
                UserCode = root.GetProperty("user_code").GetString() ?? string.Empty,
                VerificationUri = root.TryGetProperty("verification_uri", out var uri)
                    ? uri.GetString() ?? "https://github.com/login/device"
                    : "https://github.com/login/device",
                ExpiresInSeconds = root.TryGetProperty("expires_in", out var exp) ? exp.GetInt32() : 900,
                IntervalSeconds = root.TryGetProperty("interval", out var iv) ? Math.Max(5, iv.GetInt32()) : 5
            };

            return (true, info, null);
        }
        catch (OperationCanceledException)
        {
            return (false, null, "GitHub sign-in cancelled.");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Network error starting GitHub Device Flow.");
            return (false, null, "Could not reach GitHub. Check your internet connection.");
        }
    }

    public async Task<AuthResult> PollForDeviceTokenAsync(
        string clientId,
        GitHubDeviceCodeInfo codeInfo,
        CancellationToken cancellationToken = default)
    {
        int intervalSec = Math.Max(5, codeInfo.IntervalSeconds);
        DateTime deadline = DateTime.UtcNow.AddSeconds(Math.Max(60, codeInfo.ExpiresInSeconds));

        while (DateTime.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Delay(TimeSpan.FromSeconds(intervalSec), cancellationToken).ConfigureAwait(false);

            try
            {
                using var content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["client_id"] = clientId.Trim(),
                    ["device_code"] = codeInfo.DeviceCode,
                    ["grant_type"] = "urn:ietf:params:oauth:grant-type:device_code"
                });

                using var resp = await _http.PostAsync("https://github.com/login/oauth/access_token", content, cancellationToken)
                    .ConfigureAwait(false);
                string json = await resp.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                if (root.TryGetProperty("access_token", out var tokenProp))
                {
                    string accessToken = tokenProp.GetString() ?? string.Empty;
                    if (string.IsNullOrEmpty(accessToken))
                        return AuthResult.Failure("GitHub returned an empty access token.");

                    return await CompleteGitHubUserFetchAsync(accessToken, cancellationToken).ConfigureAwait(false);
                }

                if (root.TryGetProperty("error", out var errProp))
                {
                    string err = errProp.GetString() ?? string.Empty;
                    switch (err)
                    {
                        case "authorization_pending":
                            continue;
                        case "slow_down":
                            intervalSec += 5;
                            continue;
                        case "expired_token":
                            return AuthResult.Failure("GitHub device code expired. Please try again.");
                        case "access_denied":
                            return AuthResult.Failure("GitHub sign-in was denied.");
                        default:
                            string desc = root.TryGetProperty("error_description", out var d) ? d.GetString() ?? err : err;
                            return AuthResult.Failure(desc);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                return AuthResult.Failure("GitHub sign-in cancelled.");
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Error polling GitHub Device Flow.");
                return AuthResult.Failure("Network error while waiting for GitHub authorization.");
            }
        }

        return AuthResult.Failure("GitHub device code timed out.");
    }

    private async Task<AuthResult> CompleteGitHubUserFetchAsync(string accessToken, CancellationToken cancellationToken)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/user");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        req.Headers.UserAgent.ParseAdd("Kinetix/0.1-beta");
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var resp = await _http.SendAsync(req, cancellationToken).ConfigureAwait(false);
        if (!resp.IsSuccessStatusCode)
            return AuthResult.Failure($"Failed to read GitHub profile ({(int)resp.StatusCode}).");

        string json = await resp.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        long id = root.GetProperty("id").GetInt64();
        string login = root.GetProperty("login").GetString() ?? $"gh_{id}";
        string? name = root.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() : null;
        string? email = root.TryGetProperty("email", out var e) && e.ValueKind == JsonValueKind.String ? e.GetString() : null;
        string? avatarUrl = root.TryGetProperty("avatar_url", out var a) && a.ValueKind == JsonValueKind.String ? a.GetString() : null;

        string displayName = string.IsNullOrWhiteSpace(name) ? login : name.Trim();
        string handleOrEmail = string.IsNullOrWhiteSpace(email) ? $"@{login} (GitHub)" : email.Trim();

        var session = await sessionService.CreateExternalSessionAsync(
            displayName,
            handleOrEmail,
            $"GITHUB:{id}",
            AuthProvider.GitHub,
            accessToken,
            avatarUrl,
            cancellationToken).ConfigureAwait(false);

        return AuthResult.Success(session);
    }
}
