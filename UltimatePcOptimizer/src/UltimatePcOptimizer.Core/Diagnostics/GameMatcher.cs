using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Pure matching of installed software and discovered executables against the known
/// game catalog (spec fiche 63). No I/O — the Windows side gathers the inputs, this
/// decides what counts as a detected game. Fully unit-testable.
/// </summary>
public static class GameMatcher
{
    /// <param name="software">Installed software names (from the Uninstall registry).</param>
    /// <param name="executablePaths">Executable file paths discovered under launcher folders.</param>
    public static IReadOnlyList<GameInfo> Match(
        IEnumerable<SoftwareEntry> software,
        IEnumerable<string> executablePaths,
        IReadOnlyList<KnownGame>? catalog = null)
    {
        catalog ??= KnownGames.Catalog;
        var softwareList = software.ToList();
        var exeList = executablePaths.ToList();
        var found = new Dictionary<string, GameInfo>(StringComparer.Ordinal);

        foreach (var game in catalog)
        {
            // 1) Match by installed-software display name.
            foreach (var s in softwareList)
            {
                if (game.NameHints.Any(h => s.Name.Contains(h, StringComparison.OrdinalIgnoreCase)))
                {
                    found.TryAdd(game.Id, new GameInfo(game.Id, game.DisplayName,
                        s.InstallLocation, $"Logiciel installé : {s.Name}"));
                    break;
                }
            }
            if (found.ContainsKey(game.Id)) continue;

            // 2) Match by a discovered executable file name.
            foreach (var path in exeList)
            {
                var file = GetFileName(path);
                if (game.ExeHints.Any(e => string.Equals(e, file, StringComparison.OrdinalIgnoreCase)))
                {
                    found.TryAdd(game.Id, new GameInfo(game.Id, game.DisplayName,
                        GetDirectory(path), $"Exécutable détecté : {file}", ExecutablePath: path));
                    break;
                }
            }
        }

        return found.Values.OrderBy(g => g.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    // Path helpers that tolerate both Windows and forward slashes (so tests run anywhere).
    private static string GetFileName(string path)
    {
        var idx = path.LastIndexOfAny(new[] { '\\', '/' });
        return idx >= 0 ? path[(idx + 1)..] : path;
    }

    private static string? GetDirectory(string path)
    {
        var idx = path.LastIndexOfAny(new[] { '\\', '/' });
        return idx > 0 ? path[..idx] : null;
    }
}
