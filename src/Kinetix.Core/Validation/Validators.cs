using System.Text.RegularExpressions;

namespace Kinetix.Core.Validation;

public static partial class AuthValidator
{
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex EmailRegex();

    public static string? ValidateLogin(string? email, string? password)
    {
        if (string.IsNullOrWhiteSpace(email))
            return "Email address is required.";

        if (!EmailRegex().IsMatch(email.Trim()))
            return "Enter a valid email address.";

        if (string.IsNullOrEmpty(password))
            return "Password is required.";

        return null;
    }

    public static string? ValidateRegistration(string? displayName, string? email, string? password, string? confirmPassword)
    {
        if (string.IsNullOrWhiteSpace(displayName))
            return "Display name is required.";

        var trimmedName = displayName.Trim();
        if (trimmedName.Length < 2 || trimmedName.Length > 40)
            return "Display name must be between 2 and 40 characters.";

        if (string.IsNullOrWhiteSpace(email))
            return "Email address is required.";

        if (!EmailRegex().IsMatch(email.Trim()))
            return "Enter a valid email address.";

        if (string.IsNullOrEmpty(password))
            return "Password is required.";

        if (password.Length < 8)
            return "Password must be at least 8 characters long.";

        if (password != confirmPassword)
            return "Passwords do not match.";

        return null;
    }
}

public static class PathValidator
{
    public static bool TryValidateLocalDirectoryPath(string? path, out string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            errorMessage = "Directory path cannot be empty.";
            return false;
        }

        var trimmed = path.Trim();
        if (!Path.IsPathRooted(trimmed))
        {
            errorMessage = "Directory path must be an absolute path.";
            return false;
        }

        if (trimmed.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
        {
            errorMessage = "Directory path contains invalid characters.";
            return false;
        }

        try
        {
            var full = Path.GetFullPath(trimmed);
            if (string.IsNullOrWhiteSpace(full))
            {
                errorMessage = "Directory path is invalid.";
                return false;
            }
        }
        catch (Exception)
        {
            errorMessage = "Directory path format is invalid.";
            return false;
        }

        errorMessage = null;
        return true;
    }
}
