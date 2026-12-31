using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32;
using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.SystemInsight.Windows.Collectors;

/// <summary>
/// Reads the current value of each known tuning setting (spec fiche 12 conditionality):
/// Game Mode, HAGS, visual-effects level and the active power scheme. Read-only.
/// </summary>
[SupportedOSPlatform("windows")]
internal static class TuningCollector
{
    public static TuningSnapshot Collect(List<string> notes)
    {
        var map = new Dictionary<string, string?>();

        map[TuningKeys.GameMode] = ReadRegistry(RegistryHive.CurrentUser,
            @"Software\Microsoft\GameBar", "AutoGameModeEnabled");
        map[TuningKeys.Hags] = ReadRegistry(RegistryHive.LocalMachine,
            @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode");
        map[TuningKeys.VisualFx] = ReadRegistry(RegistryHive.CurrentUser,
            @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting");
        map[TuningKeys.BackgroundApps] = ReadRegistry(RegistryHive.CurrentUser,
            @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled");
        map[TuningKeys.AdvertisingId] = ReadRegistry(RegistryHive.CurrentUser,
            @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled");
        map[TuningKeys.AppLaunchTracking] = ReadRegistry(RegistryHive.CurrentUser,
            @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_TrackProgs");
        map[TuningKeys.GameDvr] = ReadRegistry(RegistryHive.CurrentUser,
            @"System\GameConfigStore", "GameDVR_Enabled");

        try { map[TuningKeys.ActivePowerPlan] = GetActivePowerScheme(); }
        catch { map[TuningKeys.ActivePowerPlan] = null; notes.Add("Réglages : plan d'alimentation actif non lisible."); }

        map[TuningKeys.TrimDisabled] = QueryTrimDisabled();

        return new TuningSnapshot(map);
    }

    private static string? ReadRegistry(RegistryHive hive, string path, string value)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
            using var key = baseKey.OpenSubKey(path);
            return key?.GetValue(value)?.ToString();
        }
        catch { return null; }
    }

    /// <summary>
    /// Reads the global NTFS TRIM state via fsutil (read-only query). Returns "0" when
    /// TRIM is active, "1" when disabled, or null if it could not be determined.
    /// </summary>
    private static string? QueryTrimDisabled()
    {
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo("fsutil", "behavior query DisableDeleteNotify")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var p = System.Diagnostics.Process.Start(psi);
            if (p is null) return null;
            var output = p.StandardOutput.ReadToEnd();
            p.WaitForExit(5000);

            // Lines look like: "NTFS DisableDeleteNotify = 0". Prefer the NTFS line.
            foreach (var line in output.Split('\n'))
            {
                if (!line.Contains("DisableDeleteNotify", StringComparison.OrdinalIgnoreCase)) continue;
                var eq = line.LastIndexOf('=');
                if (eq < 0) continue;
                var val = line[(eq + 1)..].Trim();
                if (line.Contains("NTFS", StringComparison.OrdinalIgnoreCase)) return val.StartsWith("1") ? "1" : "0";
            }
            // Fallback: any DisableDeleteNotify line.
            foreach (var line in output.Split('\n'))
                if (line.Contains("DisableDeleteNotify", StringComparison.OrdinalIgnoreCase) && line.Contains('='))
                    return line[(line.LastIndexOf('=') + 1)..].Trim().StartsWith("1") ? "1" : "0";
            return null;
        }
        catch { return null; }
    }

    private static string? GetActivePowerScheme()
    {
        IntPtr ptr = IntPtr.Zero;
        try
        {
            if (PowerGetActiveScheme(IntPtr.Zero, out ptr) != 0 || ptr == IntPtr.Zero) return null;
            var guid = Marshal.PtrToStructure<Guid>(ptr);
            return guid.ToString();
        }
        finally
        {
            if (ptr != IntPtr.Zero) LocalFree(ptr);
        }
    }

    [DllImport("powrprof.dll")]
    private static extern uint PowerGetActiveScheme(IntPtr userRootPowerKey, out IntPtr activePolicyGuid);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr hMem);
}
