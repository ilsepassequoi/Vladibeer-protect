using System.Diagnostics;
using System.Runtime.Versioning;
using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.SystemInsight.Windows.Collectors;

/// <summary>
/// Top processes by memory with a short CPU sample (spec fiche 25), and the service
/// inventory (fiche 26). Read-only; never kills a process or disables a service.
/// </summary>
[SupportedOSPlatform("windows")]
internal static class ProcessServiceCollector
{
    public static IReadOnlyList<ProcessSnapshot> CollectTopProcesses(int top, List<string> notes)
    {
        try
        {
            var processors = Environment.ProcessorCount;
            var first = new Dictionary<int, (TimeSpan cpu, DateTime at)>();
            var procs = Process.GetProcesses();

            foreach (var p in procs)
            {
                try { first[p.Id] = (p.TotalProcessorTime, DateTime.UtcNow); } catch { /* access denied */ }
            }

            Thread.Sleep(400); // short interval to derive a CPU% (fiche 25: instantané vs moyenne)

            var list = new List<ProcessSnapshot>();
            foreach (var p in procs)
            {
                try
                {
                    double cpu = 0;
                    if (first.TryGetValue(p.Id, out var f))
                    {
                        p.Refresh();
                        var deltaCpu = (p.TotalProcessorTime - f.cpu).TotalMilliseconds;
                        var deltaWall = (DateTime.UtcNow - f.at).TotalMilliseconds * processors;
                        if (deltaWall > 0) cpu = Math.Clamp(100.0 * deltaCpu / deltaWall, 0, 100);
                    }

                    string? path = null;
                    try { path = p.MainModule?.FileName; } catch { /* 32/64 or access */ }

                    list.Add(new ProcessSnapshot(
                        p.Id, p.ProcessName, null, path, Math.Round(cpu, 1),
                        p.WorkingSet64,
                        SafeUptime(p)));
                }
                catch { /* process may have exited */ }
            }

            return list.OrderByDescending(p => p.WorkingSetBytes).Take(top).ToList();
        }
        catch (Exception ex)
        {
            notes.Add($"Processus : collecte impossible ({ex.GetType().Name}).");
            return Array.Empty<ProcessSnapshot>();
        }
    }

    private static TimeSpan SafeUptime(Process p)
    {
        try { return DateTime.Now - p.StartTime; } catch { return TimeSpan.Zero; }
    }

    public static IReadOnlyList<ServiceEntry> CollectServices(List<string> notes)
    {
        var list = new List<ServiceEntry>();
        foreach (var mo in Wmi.Query(
            "SELECT Name, DisplayName, State, StartMode, StartName, PathName FROM Win32_Service"))
        {
            var name = Wmi.Str(mo, "Name") ?? "";
            var display = Wmi.Str(mo, "DisplayName") ?? name;
            var path = Wmi.Str(mo, "PathName") ?? "";
            list.Add(new ServiceEntry(
                name, display,
                Wmi.Str(mo, "State") ?? "Unknown",
                Wmi.Str(mo, "StartMode") ?? "Unknown",
                Wmi.Str(mo, "StartName"),
                Array.Empty<string>(), // dependency graph resolved on demand (fiche 26), not bulk
                ClassifyOwner(name, path)));
        }
        if (list.Count == 0) notes.Add("Services : Win32_Service n'a retourné aucun service.");
        return list.OrderBy(s => s.DisplayName, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static ServiceOwner ClassifyOwner(string name, string path)
    {
        var p = path.ToLowerInvariant();
        if (p.Contains(@"\windows\system32\drivers")) return ServiceOwner.Driver;
        if (p.Contains(@"\windows\")) return ServiceOwner.Microsoft;
        var n = name.ToLowerInvariant();
        if (n.Contains("defender") || n.Contains("sense") || n.Contains("wscsvc")) return ServiceOwner.Security;
        if (p.Length == 0) return ServiceOwner.Unknown;
        return ServiceOwner.ThirdParty;
    }
}
