using System.Management;
using System.Runtime.InteropServices;
using Kinetix.Core.Interfaces;
using Kinetix.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace Kinetix.Infrastructure.Services;

public sealed class WindowsSystemInfoService(ILogger<WindowsSystemInfoService> logger) : ISystemInfoService
{
    private ulong _prevIdleTime;
    private ulong _prevKernelTime;
    private ulong _prevUserTime;
    private bool _hasPrevCpuTimes;

    private string? _cachedOsName;
    private string? _cachedOsEdition;
    private string? _cachedOsBuild;
    private string? _cachedCpuName;
    private string? _cachedGpuName;

    public Task<SystemInfoSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            EnsureStaticHardwareRead();
            var cpuUsage = ReadCpuUsagePercent();
            var (ramTotal, ramUsed, ramPct) = ReadMemoryStatus();
            var (storageText, storagePct) = ReadSystemStorage();

            return new SystemInfoSnapshot
            {
                OsName = _cachedOsName ?? "Unavailable",
                OsEdition = _cachedOsEdition ?? "Unavailable",
                OsBuild = _cachedOsBuild ?? "Unavailable",
                CpuName = _cachedCpuName ?? "Unavailable",
                CpuUsagePercent = cpuUsage,
                RamTotalGb = ramTotal,
                RamUsedGb = ramUsed,
                RamUsagePercent = ramPct,
                StorageSummary = storageText,
                StorageUsedPercent = storagePct,
                GpuName = _cachedGpuName ?? "Unavailable",
                CapturedAtUtc = DateTime.UtcNow
            };
        }, cancellationToken);
    }

    private void EnsureStaticHardwareRead()
    {
        if (_cachedOsName is not null)
            return;

        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
            string productName = key?.GetValue("ProductName")?.ToString() ?? "Windows";
            string displayVersion = key?.GetValue("DisplayVersion")?.ToString() ?? string.Empty;
            string currentBuild = key?.GetValue("CurrentBuildNumber")?.ToString() ?? Environment.OSVersion.Version.Build.ToString();
            string ubr = key?.GetValue("UBR")?.ToString() ?? string.Empty;

            if (int.TryParse(currentBuild, out int buildNum) && buildNum >= 22000 && productName.Contains("Windows 10", StringComparison.OrdinalIgnoreCase))
            {
                productName = productName.Replace("Windows 10", "Windows 11", StringComparison.OrdinalIgnoreCase);
            }

            _cachedOsName = productName;
            _cachedOsEdition = string.IsNullOrWhiteSpace(displayVersion) ? "Windows" : displayVersion;
            _cachedOsBuild = string.IsNullOrWhiteSpace(ubr) ? $"Build {currentBuild}" : $"Build {currentBuild}.{ubr}";
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Could not read OS details from registry.");
            _cachedOsName = "Windows";
            _cachedOsEdition = "Unavailable";
            _cachedOsBuild = Environment.OSVersion.Version.ToString();
        }

        try
        {
            using var cpuKey = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
            _cachedCpuName = cpuKey?.GetValue("ProcessorNameString")?.ToString()?.Trim();
            if (string.IsNullOrWhiteSpace(_cachedCpuName))
                _cachedCpuName = "Unavailable";
        }
        catch
        {
            _cachedCpuName = "Unavailable";
        }

        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController");
            var names = new List<string>();
            foreach (var obj in searcher.Get())
            {
                var name = obj["Name"]?.ToString()?.Trim();
                if (!string.IsNullOrWhiteSpace(name))
                    names.Add(name);
            }
            _cachedGpuName = names.Count > 0 ? names[0] : "Unavailable";
        }
        catch
        {
            _cachedGpuName = "Unavailable";
        }
    }

    private double? ReadCpuUsagePercent()
    {
        try
        {
            if (!GetSystemTimes(out var idle, out var kernel, out var user))
                return null;

            ulong idleVal = ToUInt64(idle);
            ulong kernelVal = ToUInt64(kernel);
            ulong userVal = ToUInt64(user);

            if (!_hasPrevCpuTimes)
            {
                _prevIdleTime = idleVal;
                _prevKernelTime = kernelVal;
                _prevUserTime = userVal;
                _hasPrevCpuTimes = true;
                return null;
            }

            ulong idleDiff = idleVal - _prevIdleTime;
            ulong kernelDiff = kernelVal - _prevKernelTime;
            ulong userDiff = userVal - _prevUserTime;

            _prevIdleTime = idleVal;
            _prevKernelTime = kernelVal;
            _prevUserTime = userVal;

            ulong totalSys = kernelDiff + userDiff;
            if (totalSys == 0)
                return null;

            double busy = (double)(totalSys - idleDiff) / totalSys * 100.0;
            return Math.Round(Math.Clamp(busy, 0, 100), 1);
        }
        catch
        {
            return null;
        }
    }

    private static (double? TotalGb, double? UsedGb, double? UsagePercent) ReadMemoryStatus()
    {
        try
        {
            var mem = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
            if (!GlobalMemoryStatusEx(ref mem) || mem.ullTotalPhys == 0)
                return (null, null, null);

            double totalGb = Math.Round(mem.ullTotalPhys / (1024.0 * 1024.0 * 1024.0), 1);
            double availGb = mem.ullAvailPhys / (1024.0 * 1024.0 * 1024.0);
            double usedGb = Math.Round(Math.Max(0, totalGb - availGb), 1);
            double pct = Math.Round((double)(mem.ullTotalPhys - mem.ullAvailPhys) / mem.ullTotalPhys * 100.0, 1);
            return (totalGb, usedGb, pct);
        }
        catch
        {
            return (null, null, null);
        }
    }

    private static (string Summary, double? UsedPercent) ReadSystemStorage()
    {
        try
        {
            var sysDriveRoot = Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\";
            var drive = new DriveInfo(sysDriveRoot);
            if (!drive.IsReady || drive.TotalSize <= 0)
                return ("Unavailable", null);

            double totalGb = drive.TotalSize / (1024.0 * 1024.0 * 1024.0);
            double freeGb = drive.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0);
            double usedGb = Math.Max(0, totalGb - freeGb);
            double pct = Math.Round(usedGb / totalGb * 100.0, 1);
            return ($"{freeGb:F0} GB free of {totalGb:F0} GB ({sysDriveRoot.TrimEnd('\\')})", pct);
        }
        catch
        {
            return ("Unavailable", null);
        }
    }

    private static ulong ToUInt64(FILETIME ft) => ((ulong)ft.dwHighDateTime << 32) | ft.dwLowDateTime;

    [StructLayout(LayoutKind.Sequential)]
    private struct FILETIME
    {
        public uint dwLowDateTime;
        public uint dwHighDateTime;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(out FILETIME lpIdleTime, out FILETIME lpKernelTime, out FILETIME lpUserTime);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);
}
