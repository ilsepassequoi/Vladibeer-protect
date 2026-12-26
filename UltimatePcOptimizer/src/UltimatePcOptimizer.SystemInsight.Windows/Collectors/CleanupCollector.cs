using System.Runtime.Versioning;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.SystemInsight.Windows.Collectors;

/// <summary>
/// Read-only scan of well-understood temp locations (spec fiche 29). It only measures
/// sizes and ages and checks whether a file is lockable; it deletes NOTHING. The
/// keep/clean decision is made by the pure <see cref="CleanupPlanner"/>.
/// </summary>
[SupportedOSPlatform("windows")]
internal static class CleanupCollector
{
    public static CleanupScan Scan(List<string> notes)
    {
        var candidates = new List<CleanupCandidate>();
        try
        {
            var userTemp = Path.GetTempPath();
            var winTemp = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");

            AddFolder(candidates, CleanupCategory.UserTemp, userTemp, "Fichiers temporaires utilisateur");
            AddFolder(candidates, CleanupCategory.WindowsTemp, winTemp, "Fichiers temporaires Windows");
        }
        catch (Exception ex)
        {
            notes.Add($"Nettoyage : scan impossible ({ex.GetType().Name}).");
        }
        return CleanupPlanner.Plan(candidates);
    }

    private static void AddFolder(List<CleanupCandidate> into, CleanupCategory cat, string folder, string label)
    {
        if (!Directory.Exists(folder)) return;
        IEnumerable<string> entries;
        try { entries = Directory.EnumerateFileSystemEntries(folder); }
        catch { return; }

        // One candidate per top-level entry, so a single recent/locked item is excluded
        // on its own instead of disqualifying the whole folder.
        foreach (var entry in entries)
        {
            try
            {
                var (size, youngestAgeH, locked) = Measure(entry);
                if (size <= 0 && !locked) continue;
                var name = System.IO.Path.GetFileName(entry.TrimEnd('\\', '/'));
                into.Add(new CleanupCandidate(cat, $"{label} : {name}", size, youngestAgeH, locked));
            }
            catch { /* skip unreadable entry */ }
        }
    }

    private static (long size, double youngestAgeHours, bool locked) Measure(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                var fi = new FileInfo(path);
                return (fi.Length, (DateTime.UtcNow - fi.LastWriteTimeUtc).TotalHours, false);
            }

            long size = 0; double youngest = double.MaxValue; bool locked = false;
            foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
            {
                try
                {
                    var fi = new FileInfo(file);
                    size += fi.Length;
                    var ageH = (DateTime.UtcNow - fi.LastWriteTimeUtc).TotalHours;
                    if (ageH < youngest) youngest = ageH;
                }
                catch { locked = true; }
            }
            return (size, youngest == double.MaxValue ? 0 : youngest, locked);
        }
        catch { return (0, 0, true); }
    }
}
