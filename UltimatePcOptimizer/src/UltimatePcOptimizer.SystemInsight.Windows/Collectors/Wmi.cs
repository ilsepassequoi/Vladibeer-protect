using System.Management;
using System.Runtime.Versioning;

namespace UltimatePcOptimizer.SystemInsight.Windows.Collectors;

/// <summary>Small helpers around WMI/CIM queries with defensive error handling.</summary>
[SupportedOSPlatform("windows")]
internal static class Wmi
{
    /// <summary>Runs a WQL query and yields each ManagementObject; never throws to the caller.</summary>
    public static IEnumerable<ManagementObject> Query(string wql, string scope = "root\\CIMV2")
    {
        ManagementObjectSearcher? searcher = null;
        ManagementObjectCollection? results = null;
        try
        {
            searcher = new ManagementObjectSearcher(scope, wql);
            results = searcher.Get();
        }
        catch
        {
            yield break; // caller records the datum as unavailable
        }

        foreach (ManagementBaseObject mo in results)
            if (mo is ManagementObject obj)
                yield return obj;
    }

    public static string? Str(ManagementObject mo, string prop)
    {
        try { return mo[prop]?.ToString()?.Trim(); } catch { return null; }
    }

    public static long? Long(ManagementObject mo, string prop)
    {
        try { return mo[prop] is null ? null : Convert.ToInt64(mo[prop]); } catch { return null; }
    }

    public static int? Int(ManagementObject mo, string prop)
    {
        try { return mo[prop] is null ? null : Convert.ToInt32(mo[prop]); } catch { return null; }
    }

    /// <summary>Parses a WMI datetime (CIM_DATETIME) like 20240115000000.000000+000.</summary>
    public static DateTimeOffset? WmiDate(string? cimDate)
    {
        if (string.IsNullOrWhiteSpace(cimDate) || cimDate.Length < 8) return null;
        try { return ManagementDateTimeConverter.ToDateTime(cimDate); }
        catch { return null; }
    }
}
