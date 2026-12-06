using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Kinetix.App.Features.Dock;

public sealed class DockAppEntry
{
    public IntPtr Hwnd { get; init; }
    public string Title { get; init; } = string.Empty;
    public string ProcessPath { get; init; } = string.Empty;
    public string LaunchTarget { get; init; } = string.Empty;
    public bool IsPinned { get; init; }
    public bool IsRunning { get; init; }
    public bool IsActive { get; init; }
    public bool IsMinimized { get; init; }
    public ImageSource? Icon { get; init; }
}

internal static class Win32DockHelper
{
    private const int GWL_EXSTYLE = -20;
    private const long WS_EX_TOOLWINDOW = 0x00000080L;
    private const long WS_EX_NOACTIVATE = 0x08000000L;
    private const uint GW_OWNER = 4;
    private const int DWMWA_CLOAKED = 14;
    private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

    private const int WM_GETICON = 0x007F;
    private const int WM_CLOSE = 0x0010;
    private const int WM_APPCOMMAND = 0x0319;
    private const uint SMTO_ABORTIFHUNG = 0x0002;
    private const int GCLP_HICON = -14;
    private const int GCLP_HICONSM = -34;

    private const int SW_HIDE = 0;
    private const int SW_SHOW = 5;
    private const int SW_MINIMIZE = 6;
    private const int SW_RESTORE = 9;
    private const int SW_SHOWNOACTIVATE = 4;

    private const int APPCOMMAND_VOLUME_MUTE = 0x08 << 16;
    private const int APPCOMMAND_VOLUME_DOWN = 0x09 << 16;
    private const int APPCOMMAND_VOLUME_UP = 0x0A << 16;

    private const byte VK_LWIN = 0x5B;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const uint MONITOR_DEFAULTTONEAREST = 2;

    private static readonly ConcurrentDictionary<string, ImageSource?> iconCache = new(StringComparer.OrdinalIgnoreCase);

    public static void ApplyDockWindowExStyles(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
            return;

        long exStyle = GetWindowLongPtrCompat(hwnd, GWL_EXSTYLE).ToInt64();
        exStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
        SetWindowLongPtrCompat(hwnd, GWL_EXSTYLE, new IntPtr(exStyle));
    }

    public static IReadOnlyList<DockAppEntry> GetOpenWindows(IntPtr ignoreHwnd)
    {
        var list = new List<DockAppEntry>();
        var fgHwnd = GetForegroundWindow();

        EnumWindows((hwnd, _) =>
        {
            if (hwnd == IntPtr.Zero || hwnd == ignoreHwnd)
                return true;

            if (!IsWindowVisible(hwnd))
                return true;

            if (GetWindow(hwnd, GW_OWNER) != IntPtr.Zero)
                return true;

            long ex = GetWindowLongPtrCompat(hwnd, GWL_EXSTYLE).ToInt64();
            if ((ex & WS_EX_TOOLWINDOW) != 0)
                return true;

            if (DwmGetWindowAttribute(hwnd, DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0)
                return true;

            string title = ReadWindowTitle(hwnd);
            if (string.IsNullOrWhiteSpace(title) || string.Equals(title, "Program Manager", StringComparison.OrdinalIgnoreCase))
                return true;

            if (!GetWindowRect(hwnd, out var rc) || rc.Right - rc.Left <= 0 || rc.Bottom - rc.Top <= 0)
                return true;

            string procPath = ReadProcessPath(hwnd);
            if (string.Equals(Path.GetFileName(procPath), "ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase) &&
                title.StartsWith("Windows Input", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var ico = ResolveWindowIcon(hwnd, procPath);
            list.Add(new DockAppEntry
            {
                Hwnd = hwnd,
                Title = title,
                ProcessPath = procPath,
                LaunchTarget = procPath,
                IsPinned = false,
                IsRunning = true,
                IsActive = hwnd == fgHwnd,
                IsMinimized = IsIconic(hwnd),
                Icon = ico
            });

            return true;
        }, IntPtr.Zero);

        return list;
    }

    public static IReadOnlyList<DockAppEntry> GetPinnedDefaults()
    {
        var pinned = new List<DockAppEntry>();
        string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        string sysDir = Environment.GetFolderPath(Environment.SpecialFolder.System);
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        string explorerPath = Path.Combine(winDir, "explorer.exe");
        if (File.Exists(explorerPath))
        {
            pinned.Add(new DockAppEntry
            {
                Title = "File Explorer",
                ProcessPath = explorerPath,
                LaunchTarget = explorerPath,
                IsPinned = true,
                Icon = ExtractIconCached(explorerPath)
            });
        }

        string wtPath = Path.Combine(localAppData, "Microsoft", "WindowsApps", "wt.exe");
        string psPath = Path.Combine(sysDir, "WindowsPowerShell", "v1.0", "powershell.exe");
        string termTarget = File.Exists(wtPath) ? wtPath : psPath;
        if (File.Exists(termTarget))
        {
            pinned.Add(new DockAppEntry
            {
                Title = File.Exists(wtPath) ? "Terminal" : "PowerShell",
                ProcessPath = termTarget,
                LaunchTarget = termTarget,
                IsPinned = true,
                Icon = ExtractIconCached(termTarget)
            });
        }

        string notepadPath = Path.Combine(sysDir, "notepad.exe");
        if (File.Exists(notepadPath))
        {
            pinned.Add(new DockAppEntry
            {
                Title = "Notepad",
                ProcessPath = notepadPath,
                LaunchTarget = notepadPath,
                IsPinned = true,
                Icon = ExtractIconCached(notepadPath)
            });
        }

        string? selfPath = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(selfPath) && File.Exists(selfPath))
        {
            pinned.Add(new DockAppEntry
            {
                Title = "Kinetix",
                ProcessPath = selfPath,
                LaunchTarget = selfPath,
                IsPinned = true,
                Icon = ExtractIconCached(selfPath)
            });
        }

        return pinned;
    }

    public static void FocusOrToggleWindow(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
            return;

        if (GetForegroundWindow() == hwnd && !IsIconic(hwnd))
        {
            ShowWindow(hwnd, SW_MINIMIZE);
            return;
        }

        if (IsIconic(hwnd))
        {
            ShowWindow(hwnd, SW_RESTORE);
        }

        SetForegroundWindow(hwnd);
    }

    public static void CloseWindow(IntPtr hwnd)
    {
        if (hwnd != IntPtr.Zero)
            PostMessage(hwnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
    }

    public static void LaunchProcess(string target)
    {
        if (string.IsNullOrWhiteSpace(target))
            return;

        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch
        {

        }
    }

    public static void OpenStartMenu()
    {
        keybd_event(VK_LWIN, 0, 0, UIntPtr.Zero);
        keybd_event(VK_LWIN, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
    }

    public static void AdjustVolume(IntPtr ownerHwnd, int delta)
    {
        if (ownerHwnd == IntPtr.Zero)
            return;

        int cmd = delta > 0 ? APPCOMMAND_VOLUME_UP : APPCOMMAND_VOLUME_DOWN;
        SendMessageTimeout(ownerHwnd, WM_APPCOMMAND, ownerHwnd, new IntPtr(cmd), SMTO_ABORTIFHUNG, 150, out _);
    }

    public static void ToggleMute(IntPtr ownerHwnd)
    {
        if (ownerHwnd == IntPtr.Zero)
            return;

        SendMessageTimeout(ownerHwnd, WM_APPCOMMAND, ownerHwnd, new IntPtr(APPCOMMAND_VOLUME_MUTE), SMTO_ABORTIFHUNG, 150, out _);
    }

    public static void SetNativeTaskbarVisible(bool visible)
    {
        int cmd = visible ? SW_SHOW : SW_HIDE;
        var mainBar = FindWindow("Shell_TrayWnd", null);
        if (mainBar != IntPtr.Zero)
            ShowWindow(mainBar, cmd);

        IntPtr sec = IntPtr.Zero;
        while (true)
        {
            sec = FindWindowEx(IntPtr.Zero, sec, "Shell_SecondaryTrayWnd", null);
            if (sec == IntPtr.Zero)
                break;
            ShowWindow(sec, cmd);
        }
    }

    public static bool ShouldAutoHide(IntPtr dockHwnd, string position)
    {
        var fg = GetForegroundWindow();
        if (fg == IntPtr.Zero || fg == dockHwnd)
            return false;

        string cls = ReadClassName(fg);
        if (string.Equals(cls, "Shell_TrayWnd", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(cls, "Shell_SecondaryTrayWnd", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(cls, "Progman", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(cls, "WorkerW", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!GetWindowRect(fg, out var fgRect))
            return false;

        var mon = MonitorFromWindow(fg, MONITOR_DEFAULTTONEAREST);
        var mi = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if (!GetMonitorInfo(mon, ref mi))
            return false;

        bool coversScreen = fgRect.Left <= mi.rcMonitor.Left + 2 &&
                            fgRect.Top <= mi.rcMonitor.Top + 2 &&
                            fgRect.Right >= mi.rcMonitor.Right - 2 &&
                            fgRect.Bottom >= mi.rcMonitor.Bottom - 2;

        if (!IsZoomed(fg) && !coversScreen)
            return false;

        if (GetCursorPos(out var pt))
        {
            if (dockHwnd != IntPtr.Zero && GetWindowRect(dockHwnd, out var dockRect))
            {
                if (pt.X >= dockRect.Left && pt.X <= dockRect.Right &&
                    pt.Y >= dockRect.Top && pt.Y <= dockRect.Bottom)
                {
                    return false;
                }
            }

            bool isTop = string.Equals(position, "Top", StringComparison.OrdinalIgnoreCase);
            if (isTop && pt.Y <= mi.rcMonitor.Top + 16)
                return false;
            if (!isTop && pt.Y >= mi.rcMonitor.Bottom - 16)
                return false;
        }

        return true;
    }

    public static void ShowTopmostNoActivate(IntPtr hwnd)
    {
        if (hwnd != IntPtr.Zero)
            ShowWindow(hwnd, SW_SHOWNOACTIVATE);
    }

    private static string ReadWindowTitle(IntPtr hwnd)
    {
        int len = GetWindowTextLength(hwnd);
        if (len <= 0)
            return string.Empty;

        var sb = new StringBuilder(len + 1);
        GetWindowText(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    private static string ReadClassName(IntPtr hwnd)
    {
        var sb = new StringBuilder(128);
        GetClassName(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    private static string ReadProcessPath(IntPtr hwnd)
    {
        try
        {
            GetWindowThreadProcessId(hwnd, out uint pid);
            if (pid == 0)
                return string.Empty;

            var hProc = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (hProc == IntPtr.Zero)
                return string.Empty;

            try
            {
                var sb = new StringBuilder(512);
                int size = sb.Capacity;
                return QueryFullProcessImageName(hProc, 0, sb, ref size) ? sb.ToString() : string.Empty;
            }
            finally
            {
                CloseHandle(hProc);
            }
        }
        catch
        {
            return string.Empty;
        }
    }

    private static ImageSource? ResolveWindowIcon(IntPtr hwnd, string procPath)
    {
        if (!string.IsNullOrWhiteSpace(procPath) && iconCache.TryGetValue(procPath, out var cached))
            return cached;

        IntPtr hIcon = IntPtr.Zero;
        if (SendMessageTimeout(hwnd, WM_GETICON, new IntPtr(1), IntPtr.Zero, SMTO_ABORTIFHUNG, 60, out var bigRes) != IntPtr.Zero)
            hIcon = bigRes;

        if (hIcon == IntPtr.Zero && SendMessageTimeout(hwnd, WM_GETICON, new IntPtr(2), IntPtr.Zero, SMTO_ABORTIFHUNG, 60, out var smallRes) != IntPtr.Zero)
            hIcon = smallRes;

        if (hIcon == IntPtr.Zero)
            hIcon = GetClassLongPtrCompat(hwnd, GCLP_HICON);

        if (hIcon == IntPtr.Zero)
            hIcon = GetClassLongPtrCompat(hwnd, GCLP_HICONSM);

        if (hIcon != IntPtr.Zero)
        {
            var src = BitmapFromHIcon(hIcon);
            if (src is not null)
            {
                if (!string.IsNullOrWhiteSpace(procPath))
                    iconCache.TryAdd(procPath, src);
                return src;
            }
        }

        return ExtractIconCached(procPath);
    }

    private static ImageSource? ExtractIconCached(string exePath)
    {
        if (string.IsNullOrWhiteSpace(exePath))
            return null;

        if (iconCache.TryGetValue(exePath, out var cached))
            return cached;

        var large = new IntPtr[1];
        uint count = ExtractIconEx(exePath, 0, large, null, 1);
        if (count == 0 || large[0] == IntPtr.Zero)
            return null;

        try
        {
            var src = BitmapFromHIcon(large[0]);
            if (src is not null)
                iconCache.TryAdd(exePath, src);
            return src;
        }
        finally
        {
            DestroyIcon(large[0]);
        }
    }

    private static ImageSource? BitmapFromHIcon(IntPtr hIcon)
    {
        if (hIcon == IntPtr.Zero)
            return null;

        try
        {
            var bmp = Imaging.CreateBitmapSourceFromHIcon(hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    private static IntPtr GetWindowLongPtrCompat(IntPtr hWnd, int nIndex) =>
        IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, nIndex) : new IntPtr(GetWindowLong32(hWnd, nIndex));

    private static IntPtr SetWindowLongPtrCompat(IntPtr hWnd, int nIndex, IntPtr dwNewLong) =>
        IntPtr.Size == 8 ? SetWindowLongPtr64(hWnd, nIndex, dwNewLong) : new IntPtr(SetWindowLong32(hWnd, nIndex, dwNewLong.ToInt32()));

    private static IntPtr GetClassLongPtrCompat(IntPtr hWnd, int nIndex) =>
        IntPtr.Size == 8 ? GetClassLongPtr64(hWnd, nIndex) : new IntPtr(GetClassLong32(hWnd, nIndex));

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsZoomed(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

    [DllImport("user32.dll")]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessageTimeout(
        IntPtr hWnd,
        uint Msg,
        IntPtr wParam,
        IntPtr lParam,
        uint fuFlags,
        uint uTimeout,
        out IntPtr lpdwResult);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string lpClassName, string? lpWindowName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string? lpszWindow);

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

    [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
    private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
    private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
    private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
    private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll", EntryPoint = "GetClassLong")]
    private static extern uint GetClassLong32(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetClassLongPtr")]
    private static extern IntPtr GetClassLongPtr64(IntPtr hWnd, int nIndex);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool QueryFullProcessImageName(IntPtr hProcess, int dwFlags, StringBuilder lpExeName, ref int lpdwSize);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr hObject);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern uint ExtractIconEx(string lpszFile, int nIconIndex, IntPtr[]? phiconLarge, IntPtr[]? phiconSmall, uint nIcons);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr hIcon);
}
