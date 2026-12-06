using System.Runtime.InteropServices;
using System.Security;
using Kinetix.Core.Interfaces;
using Microsoft.Win32;

namespace Kinetix.Infrastructure.Windows;

public sealed class WindowsRegistryAdapter : IRegistryAdapter
{
    public static readonly HashSet<string> AllowedRelativePaths = new(StringComparer.OrdinalIgnoreCase)
    {
        @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced",
        @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager",
        @"Software\Microsoft\Windows\DWM",
        @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"
    };

    public (bool Exists, string ValueKind, object? Value) ReadCurrentUserValue(string relativeSubKeyPath, string valueName)
    {
        EnsureAllowed(relativeSubKeyPath);
        using var key = Registry.CurrentUser.OpenSubKey(relativeSubKeyPath, writable: false);
        if (key is null)
            return (false, "DWord", null);

        var val = key.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        if (val is null)
            return (false, "DWord", null);

        var kind = key.GetValueKind(valueName).ToString();
        return (true, kind, val);
    }

    public void WriteCurrentUserValue(string relativeSubKeyPath, string valueName, string valueKind, object value)
    {
        EnsureAllowed(relativeSubKeyPath);
        using var key = Registry.CurrentUser.CreateSubKey(relativeSubKeyPath, writable: true)
            ?? throw new InvalidOperationException($"Could not open HKCU\\{relativeSubKeyPath}");

        var regKind = Enum.TryParse<RegistryValueKind>(valueKind, ignoreCase: true, out var parsed)
            ? parsed
            : RegistryValueKind.DWord;

        object normalized = regKind == RegistryValueKind.DWord
            ? Convert.ToInt32(value)
            : value;

        key.SetValue(valueName, normalized, regKind);
    }

    public void DeleteCurrentUserValue(string relativeSubKeyPath, string valueName)
    {
        EnsureAllowed(relativeSubKeyPath);
        using var key = Registry.CurrentUser.OpenSubKey(relativeSubKeyPath, writable: true);
        key?.DeleteValue(valueName, throwOnMissingValue: false);
    }

    public void BroadcastSettingChange(string area = "Environment")
    {
        const int HWND_BROADCAST = 0xffff;
        const uint WM_SETTINGCHANGE = 0x001A;
        const uint SMTO_ABORTIFHUNG = 0x0002;

        SendMessageTimeout(
            new IntPtr(HWND_BROADCAST),
            WM_SETTINGCHANGE,
            UIntPtr.Zero,
            area,
            SMTO_ABORTIFHUNG,
            1000,
            out _);

        SHChangeNotify(0x08000000 , 0x0000, IntPtr.Zero, IntPtr.Zero);
    }

    public static void EnsureAllowed(string relativeSubKeyPath)
    {
        if (string.IsNullOrWhiteSpace(relativeSubKeyPath) ||
            !AllowedRelativePaths.Contains(relativeSubKeyPath.Trim()))
        {
            throw new SecurityException($"Registry path '{relativeSubKeyPath}' is not in the Kinetix Tier 1 allowlist.");
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SendMessageTimeout(
        IntPtr hWnd,
        uint Msg,
        UIntPtr wParam,
        string lParam,
        uint fuFlags,
        uint uTimeout,
        out UIntPtr lpdwResult);

    [DllImport("shell32.dll")]
    private static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);
}

public sealed class WindowsTaskbarCompositionAdapter : ITaskbarCompositionAdapter
{
    private const int WCA_ACCENT_POLICY = 19;

    private enum AccentState
    {
        ACCENT_DISABLED = 0,
        ACCENT_ENABLE_GRADIENT = 1,
        ACCENT_ENABLE_TRANSPARENTGRADIENT = 2,
        ACCENT_ENABLE_BLURBEHIND = 3,
        ACCENT_ENABLE_ACRYLICBLURBEHIND = 4
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AccentPolicy
    {
        public AccentState AccentState;
        public int AccentFlags;
        public uint GradientColor;
        public int AnimationId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowCompositionAttributeData
    {
        public int Attribute;
        public IntPtr Data;
        public int SizeOfData;
    }

    public bool ApplyTaskbarStyle(string style, int opacityPercent)
    {
        var handles = FindTaskbarHandles();
        if (handles.Count == 0)
            return false;

        int clamped = Math.Clamp(opacityPercent, 0, 100);
        byte alpha = (byte)Math.Round(clamped / 100.0 * 255.0);
        if (string.Equals(style, "Acrylic", StringComparison.OrdinalIgnoreCase) && alpha == 0)
            alpha = 1;

        uint abgr = ((uint)alpha << 24) | (0x14u << 16) | (0x10u << 8) | 0x0Eu;

        var accentState = style.ToLowerInvariant() switch
        {
            "blur" => AccentState.ACCENT_ENABLE_BLURBEHIND,
            "acrylic" => AccentState.ACCENT_ENABLE_ACRYLICBLURBEHIND,
            "matte" => AccentState.ACCENT_ENABLE_GRADIENT,
            _ => AccentState.ACCENT_ENABLE_TRANSPARENTGRADIENT
        };

        var policy = new AccentPolicy
        {
            AccentState = accentState,
            AccentFlags = 2,
            GradientColor = abgr,
            AnimationId = 0
        };

        bool anyOk = false;
        foreach (var hwnd in handles)
        {
            if (ApplyPolicy(hwnd, policy))
                anyOk = true;
        }
        return anyOk;
    }

    public void RestoreDefaultTaskbar()
    {
        var policy = new AccentPolicy
        {
            AccentState = AccentState.ACCENT_DISABLED,
            AccentFlags = 0,
            GradientColor = 0,
            AnimationId = 0
        };

        foreach (var hwnd in FindTaskbarHandles())
        {
            ApplyPolicy(hwnd, policy);
        }
    }

    private static List<IntPtr> FindTaskbarHandles()
    {
        var handles = new List<IntPtr>();
        var main = FindWindow("Shell_TrayWnd", null);
        if (main != IntPtr.Zero)
            handles.Add(main);

        IntPtr secondary = IntPtr.Zero;
        while (true)
        {
            secondary = FindWindowEx(IntPtr.Zero, secondary, "Shell_SecondaryTrayWnd", null);
            if (secondary == IntPtr.Zero)
                break;
            handles.Add(secondary);
        }

        return handles;
    }

    private static bool ApplyPolicy(IntPtr hwnd, AccentPolicy policy)
    {
        int size = Marshal.SizeOf<AccentPolicy>();
        IntPtr ptr = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(policy, ptr, false);
            var data = new WindowCompositionAttributeData
            {
                Attribute = WCA_ACCENT_POLICY,
                Data = ptr,
                SizeOfData = size
            };
            return SetWindowCompositionAttribute(hwnd, ref data) != 0;
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindWindow(string lpClassName, string? lpWindowName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string? lpszWindow);

    [DllImport("user32.dll")]
    private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);
}
