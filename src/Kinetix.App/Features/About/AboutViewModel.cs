using System.Runtime.InteropServices;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Kinetix.App.Features.About;

public partial class AboutViewModel : ObservableObject
{
    public string AppName => "Kinetix";
    public string AppVersion => "0.1.0-beta";
    public string BuildChannel => "Beta · Windows 10/11 · Tier 1 Engine";
    public string DotNetVersion => RuntimeInformation.FrameworkDescription;
    public string OsArchitecture => RuntimeInformation.OSArchitecture.ToString();

    public string Description =>
        "Kinetix v0.1-beta is a native Windows 10/11 desktop customization and mod manager built with C#, .NET 10, WPF, MVVM, and SQLite. " +
        "Tier 1 mods apply real, non-invasive HKCU registry and Win32 taskbar composition tweaks with automatic SQLite rollback backups.";

    public string ScopeNotice =>
        "Safe Mode recovery: launch Kinetix with --safe-mode (or hold Shift on startup) to revert and disable all active mods. " +
        "Ratings and reports are saved locally. Online app releases are not configured yet.";

    public IReadOnlyList<LibraryAcknowledgement> Acknowledgements { get; } =
    [
        new("Lucide Icons", "ISC License", "Vector stroke icons stored locally in Resources/Icons."),
        new("Inter Typeface", "SIL Open Font License 1.1", "Primary UI font family bundled in Resources/Fonts."),
        new("JetBrains Mono", "SIL Open Font License 1.1", "Monospace font for versions, hashes, and diagnostic values."),
        new("CommunityToolkit.Mvvm", "MIT License", "MVVM observable objects and relay commands."),
        new("Entity Framework Core + SQLite", "MIT License", "Local relational persistence and automatic mod rollback backups."),
        new("Konscious.Security.Cryptography.Argon2", "MIT License", "Argon2id local password hashing."),
        new("Serilog", "Apache-2.0 License", "Rolling local diagnostic log files.")
    ];

    public sealed record LibraryAcknowledgement(string Name, string License, string Purpose);
}
