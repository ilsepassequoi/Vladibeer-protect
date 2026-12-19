using UltimatePcOptimizer.Core.Backup;
using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Selects the per-game profile changes that belong to one game (spec fiche 69,
/// "restauration par jeu"). Per-game rules follow the id convention
/// <c>GAME.PROFILE.&lt;type&gt;.&lt;gameId&gt;</c> (e.g. <c>GAME.PROFILE.FSO.fortnite</c>),
/// so a game is identified by the rule-id <b>suffix</b>, not a plain prefix — the generic
/// <see cref="BackupGrouping.ByRulePrefix"/> cannot target one game across several profile
/// rule types. Matching uses a dot boundary so one game id can never be mistaken for
/// another. Pure, no I/O, unit-tested.
/// </summary>
public static class GameProfileScope
{
    /// <summary>Namespace prefix shared by every per-game profile rule id.</summary>
    public const string ProfileRulePrefix = "GAME.PROFILE.";

    /// <summary>True when <paramref name="ruleId"/> is a per-game profile change for the game.</summary>
    public static bool BelongsToGame(string ruleId, string gameId)
    {
        if (string.IsNullOrEmpty(ruleId) || string.IsNullOrEmpty(gameId))
            return false;
        return ruleId.StartsWith(ProfileRulePrefix, StringComparison.Ordinal)
            && ruleId.EndsWith("." + gameId, StringComparison.Ordinal);
    }

    /// <summary>Backup entries for one game's profile, newest first (fiche 69 per-game restore).</summary>
    public static IReadOnlyList<BackupEntry> BackupsForGame(IEnumerable<BackupEntry> entries, string gameId) =>
        entries.Where(e => BelongsToGame(e.RuleId, gameId))
               .OrderByDescending(e => e.CapturedAt)
               .ToList();

    /// <summary>Recommendations belonging to one game's profile.</summary>
    public static IReadOnlyList<Recommendation> RecommendationsForGame(IEnumerable<Recommendation> recommendations, string gameId) =>
        recommendations.Where(r => BelongsToGame(r.RuleId, gameId)).ToList();

    /// <summary>
    /// The detected games that have at least one profile backup to restore, so the UI can
    /// offer "Restaurer les réglages de &lt;jeu&gt;" only for games there is something to undo.
    /// </summary>
    public static IReadOnlyList<GameInfo> GamesWithBackups(IEnumerable<GameInfo> detected, IEnumerable<BackupEntry> entries)
    {
        var entryList = entries.ToList();
        return detected.Where(g => entryList.Any(e => BelongsToGame(e.RuleId, g.Id))).ToList();
    }
}
