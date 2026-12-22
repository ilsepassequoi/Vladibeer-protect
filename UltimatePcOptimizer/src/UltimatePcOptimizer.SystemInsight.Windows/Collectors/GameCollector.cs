using System.Runtime.Versioning;

namespace UltimatePcOptimizer.SystemInsight.Windows.Collectors;

/// <summary>
/// Discovers game executables at well-known launcher locations (spec fiche 63). It
/// probes a curated list of likely paths rather than deep-scanning the disk, so it is
/// fast and bounded. Read-only; it only checks whether files exist.
/// </summary>
[SupportedOSPlatform("windows")]
internal static class GameCollector
{
    public static IReadOnlyList<string> DiscoverExecutables(List<string> notes)
    {
        var found = new List<string>();
        try
        {
            var pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            var pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            // Curated candidate paths for the catalog's games (default installs).
            string[] candidates =
            {
                Path(pf, @"Epic Games\Fortnite\FortniteGame\Binaries\Win64\FortniteClient-Win64-Shipping.exe"),
                Path(pf, @"Riot Games\VALORANT\live\VALORANT.exe"),
                Path(pf, @"Riot Games\Riot Client\RiotClientServices.exe"),
                Path(pf86, @"Steam\steamapps\common\Counter-Strike Global Offensive\game\bin\win64\cs2.exe"),
                Path(pf, @"Steam\steamapps\common\Counter-Strike Global Offensive\game\bin\win64\cs2.exe"),
                Path(pf86, @"Overwatch\_retail_\Overwatch.exe"),
                Path(pf, @"Riot Games\League of Legends\LeagueClient.exe"),
                Path(local, @"Riot Games\Riot Client\RiotClientServices.exe"),
            };

            foreach (var c in candidates)
            {
                try { if (!string.IsNullOrEmpty(c) && File.Exists(c)) found.Add(c); }
                catch { /* ignore inaccessible paths */ }
            }
        }
        catch (Exception ex)
        {
            notes.Add($"Jeux : détection par chemins impossible ({ex.GetType().Name}).");
        }
        return found;
    }

    private static string Path(string baseDir, string rel) =>
        string.IsNullOrEmpty(baseDir) ? "" : System.IO.Path.Combine(baseDir, rel);
}
