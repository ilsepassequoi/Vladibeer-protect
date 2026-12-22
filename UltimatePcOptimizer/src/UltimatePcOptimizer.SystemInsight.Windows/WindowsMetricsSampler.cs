using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using UltimatePcOptimizer.Core.Abstractions;

namespace UltimatePcOptimizer.SystemInsight.Windows;

/// <summary>
/// Live metrics via Win32 (spec fiche 91). Global CPU% from GetSystemTimes deltas,
/// memory from GlobalMemoryStatusEx. No performance-counter dependency; cheap enough
/// to call on a 1 s timer. Read-only.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsMetricsSampler : IMetricsSampler
{
    private ulong _prevIdle, _prevKernel, _prevUser;
    private bool _hasPrev;

    public MetricSample Sample()
    {
        double cpu = 0;
        if (GetSystemTimes(out var idle, out var kernel, out var user))
        {
            ulong i = ToU(idle), k = ToU(kernel), u = ToU(user);
            if (_hasPrev)
            {
                ulong idleDelta = i - _prevIdle;
                ulong totalDelta = (k - _prevKernel) + (u - _prevUser); // kernel incl. idle
                if (totalDelta > 0)
                    cpu = Math.Clamp(100.0 * (totalDelta - idleDelta) / totalDelta, 0, 100);
            }
            _prevIdle = i; _prevKernel = k; _prevUser = u; _hasPrev = true;
        }

        double usedPct = 0; long usedBytes = 0;
        var mem = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
        if (GlobalMemoryStatusEx(ref mem))
        {
            usedPct = mem.dwMemoryLoad;
            usedBytes = (long)(mem.ullTotalPhys - mem.ullAvailPhys);
        }

        return new MetricSample(DateTimeOffset.UtcNow, Math.Round(cpu, 1), usedPct, usedBytes);
    }

    private static ulong ToU(FILETIME ft) => ((ulong)(uint)ft.dwHighDateTime << 32) | (uint)ft.dwLowDateTime;

    [StructLayout(LayoutKind.Sequential)]
    private struct FILETIME { public int dwLowDateTime; public int dwHighDateTime; }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemTimes(out FILETIME idleTime, out FILETIME kernelTime, out FILETIME userTime);

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys, ullAvailPhys;
        public ulong ullTotalPageFile, ullAvailPageFile;
        public ulong ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);
}
