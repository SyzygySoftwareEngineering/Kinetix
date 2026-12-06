using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;

namespace Kinetix.App.Features.Auth;

public partial class AuthViewModel : ObservableObject
{
    private readonly IAuthService _authService;
    private readonly IGitHubAuthService _gitHubAuthService;
    private readonly ISettingsService _settingsService;
    private readonly INotificationService _notificationService;

    private CancellationTokenSource? _gitHubCts;

    public event EventHandler<UserSession>? Authenticated;

    [ObservableProperty]
    private bool _isRegisterMode;

    [ObservableProperty]
    private string _displayName = string.Empty;

    [ObservableProperty]
    private string _email = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private string _confirmPassword = string.Empty;

    [ObservableProperty]
    private bool _isPasswordVisible;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string _gitHubClientId = string.Empty;

    [ObservableProperty]
    private bool _isGitHubClientConfigExpanded;

    [ObservableProperty]
    private bool _isGitHubDeviceFlowActive;

    [ObservableProperty]
    private string _gitHubUserCode = string.Empty;

    [ObservableProperty]
    private string _gitHubVerificationUri = "https://github.com/login/device";

    [ObservableProperty]
    private string _gitHubStatusText = "Waiting for GitHub authorization...";

    public string HeadingText => IsRegisterMode ? "Create local account" : "Sign in to Kinetix";
    public string SubtitleText => IsRegisterMode
        ? "Create a local account or sign in with GitHub."
        : "Sign in to rate or report mods, or explore as a guest.";
    public string PrimaryActionText => IsBusy
        ? (IsRegisterMode ? "Creating account..." : "Signing in...")
        : (IsRegisterMode ? "Create Account" : "Sign In");

    public AuthViewModel(
        IAuthService authService,
        IGitHubAuthService gitHubAuthService,
        ISettingsService settingsService,
        INotificationService notificationService)
    {
        _authService = authService;
        _gitHubAuthService = gitHubAuthService;
        _settingsService = settingsService;
        _notificationService = notificationService;

        var envClientId = Environment.GetEnvironmentVariable("KINETIX_GITHUB_CLIENT_ID");
        GitHubClientId = !string.IsNullOrWhiteSpace(envClientId)
            ? envClientId.Trim()
            : _settingsService.Current.GitHubOAuthClientId;
    }

    public void SyncClientIdFromSettings()
    {
        if (string.IsNullOrWhiteSpace(GitHubClientId))
        {
            var envClientId = Environment.GetEnvironmentVariable("KINETIX_GITHUB_CLIENT_ID");
            GitHubClientId = !string.IsNullOrWhiteSpace(envClientId)
                ? envClientId.Trim()
                : _settingsService.Current.GitHubOAuthClientId;
        }
    }

    partial void OnIsRegisterModeChanged(bool value)
    {
        ErrorMessage = null;
        OnPropertyChanged(nameof(HeadingText));
        OnPropertyChanged(nameof(SubtitleText));
        OnPropertyChanged(nameof(PrimaryActionText));
    }

    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(PrimaryActionText));
        SubmitCommand.NotifyCanExecuteChanged();
        ContinueAsGuestCommand.NotifyCanExecuteChanged();
        StartGitHubLoginCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void SwitchToLogin() => IsRegisterMode = false;

    [RelayCommand]
    private void SwitchToRegister() => IsRegisterMode = true;

    [RelayCommand]
    private void TogglePasswordVisibility() => IsPasswordVisible = !IsPasswordVisible;

    [RelayCommand]
    private void ToggleGitHubClientConfig() => IsGitHubClientConfigExpanded = !IsGitHubClientConfigExpanded;

    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private async Task StartGitHubLoginAsync()
    {
        SyncClientIdFromSettings();
        if (string.IsNullOrWhiteSpace(GitHubClientId))
        {
            IsGitHubClientConfigExpanded = true;
            ErrorMessage = "Enter a GitHub OAuth App Client ID (with Device Flow enabled) to sign in with GitHub.";
            return;
        }

        ErrorMessage = null;
        IsBusy = true;

        try
        {

            if (!string.Equals(_settingsService.Current.GitHubOAuthClientId, GitHubClientId.Trim(), StringComparison.Ordinal))
            {
                var updated = _settingsService.Current.Clone();
                updated.GitHubOAuthClientId = GitHubClientId.Trim();
                await _settingsService.SaveAsync(updated);
            }

            var start = await _gitHubAuthService.StartDeviceFlowAsync(GitHubClientId.Trim());
            if (!start.Succeeded || start.CodeInfo is null)
            {
                ErrorMessage = start.ErrorMessage ?? "Could not start GitHub Device Flow.";
                return;
            }

            GitHubUserCode = start.CodeInfo.UserCode;
            GitHubVerificationUri = start.CodeInfo.VerificationUri;
            GitHubStatusText = "Waiting for GitHub authorization in your browser...";
            IsGitHubDeviceFlowActive = true;

            _gitHubCts?.Cancel();
            _gitHubCts = new CancellationTokenSource();
            var result = await _gitHubAuthService.PollForDeviceTokenAsync(GitHubClientId.Trim(), start.CodeInfo, _gitHubCts.Token);

            IsGitHubDeviceFlowActive = false;
            if (!result.Succeeded || result.Session is null)
            {
                ErrorMessage = result.ErrorMessage ?? "GitHub sign-in did not complete.";
                return;
            }

            _notificationService.Show("Signed in with GitHub", $"Welcome, {result.Session.DisplayName}.", ToastSeverity.Success);
            Authenticated?.Invoke(this, result.Session);
        }
        finally
        {
            IsGitHubDeviceFlowActive = false;
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void CopyCodeAndOpenGitHub()
    {
        if (!string.IsNullOrWhiteSpace(GitHubUserCode))
        {
            System.Windows.Clipboard.SetText(GitHubUserCode);
            _notificationService.Show("Code copied", $"Copied {GitHubUserCode} to clipboard.", ToastSeverity.Info);
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = GitHubVerificationUri,
            UseShellExecute = true
        });
    }

    [RelayCommand]
    private void CancelGitHubLogin()
    {
        _gitHubCts?.Cancel();
        IsGitHubDeviceFlowActive = false;
        IsBusy = false;
    }

    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private async Task ContinueAsGuestAsync()
    {
        if (IsBusy) return;
        ErrorMessage = null;
        IsBusy = true;
        try
        {
            var guestSession = await _authService.ContinueAsGuestAsync();
            Password = string.Empty;
            ConfirmPassword = string.Empty;
            Authenticated?.Invoke(this, guestSession);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private async Task SubmitAsync()
    {
        if (IsBusy)
            return;

        ErrorMessage = null;
        IsBusy = true;

        try
        {
            AuthResult result = IsRegisterMode
                ? await _authService.RegisterAsync(DisplayName, Email, Password, ConfirmPassword)
                : await _authService.LoginAsync(Email, Password);

            if (!result.Succeeded || result.Session is null)
            {
                ErrorMessage = result.ErrorMessage ?? "Authentication failed.";
                _notificationService.Show("Authentication error", ErrorMessage, ToastSeverity.Error);
                return;
            }

            Password = string.Empty;
            ConfirmPassword = string.Empty;
            Authenticated?.Invoke(this, result.Session);
        }
        catch (Exception)
        {
            ErrorMessage = "An unexpected local error occurred while authenticating.";
            _notificationService.Show("Authentication error", ErrorMessage, ToastSeverity.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanSubmit() => !IsBusy;
}
