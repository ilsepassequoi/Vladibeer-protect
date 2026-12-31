using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Pure profile suggester (spec fiche 96 — profils adaptatifs). From the signals already in the
/// inventory — detected games and detected streaming tools — it suggests which
/// <see cref="UsageScenario"/> fits best:
/// <list type="bullet">
///   <item>games + streaming tool → <see cref="UsageScenario.Mixed"/>;</item>
///   <item>streaming tool, no game → <see cref="UsageScenario.Streaming"/>;</item>
///   <item>game, no streaming tool → <see cref="UsageScenario.Competitive"/>;</item>
///   <item>neither → <see cref="UsageScenario.General"/>.</item>
/// </list>
///
/// <para>Honesty (fiche 00): this is a <b>suggestion</b>, not an action. The app never switches
/// the active profile on its own — the user chooses. It makes no performance promise; it only
/// reads which software is present and names the evidence, so the user can see exactly why the
/// suggestion was made.</para>
/// </summary>
public static class ProfileRecommender
{
    /// <summary>Maximum number of names listed per signal before an ellipsis, to keep the evidence short.</summary>
    public const int MaxNamesListed = 3;

    /// <summary>Suggests a profile from the detected games and streaming tools in <paramref name="inventory"/>.</summary>
    public static ProfileRecommendation Recommend(HardwareInventory inventory)
    {
        ArgumentNullException.ThrowIfNull(inventory);

        var games = inventory.DetectedGames ?? Array.Empty<GameInfo>();
        var streaming = inventory.StreamingTools ?? Array.Empty<StreamingToolInfo>();
        bool hasGames = games.Count > 0;
        bool hasStreaming = streaming.Count > 0;

        UsageScenario suggested =
            hasGames && hasStreaming ? UsageScenario.Mixed
            : hasStreaming ? UsageScenario.Streaming
            : hasGames ? UsageScenario.Competitive
            : UsageScenario.General;

        var signals = new List<string>();
        if (hasGames)
            signals.Add($"{games.Count} jeu(x) détecté(s) : {Join(games.Select(g => g.Name))}");
        if (hasStreaming)
            signals.Add($"Outil(s) de streaming détecté(s) : {Join(streaming.Select(s => s.Name))}");

        string why = suggested switch
        {
            UsageScenario.Mixed =>
                "Des jeux et un outil de streaming sont présents : le profil Mixte équilibre la " +
                "réactivité en jeu et la stabilité de diffusion.",
            UsageScenario.Streaming =>
                "Un outil de streaming est présent sans jeu détecté : le profil Streaming privilégie " +
                "la stabilité de diffusion.",
            UsageScenario.Competitive =>
                "Des jeux sont présents sans outil de streaming : le profil Compétition privilégie la " +
                "réactivité.",
            _ =>
                "Ni jeu ni outil de streaming détecté : le profil Général reste prudent et polyvalent."
        };

        string rationale = why +
            " C'est une suggestion : vous choisissez le profil, l'application n'en change jamais seule.";

        return new ProfileRecommendation(suggested, rationale, signals);
    }

    private static string Join(IEnumerable<string> names)
    {
        var list = names.Where(n => !string.IsNullOrWhiteSpace(n)).ToList();
        if (list.Count == 0) return "(sans nom)";
        var shown = string.Join(", ", list.Take(MaxNamesListed));
        return list.Count > MaxNamesListed ? shown + ", …" : shown;
    }
}

/// <summary>Result of <see cref="ProfileRecommender.Recommend"/>.</summary>
/// <param name="Suggested">The suggested profile.</param>
/// <param name="Rationale">Honest, user-facing explanation that names it as a suggestion.</param>
/// <param name="Signals">The evidence the suggestion is based on (empty when nothing was detected).</param>
public sealed record ProfileRecommendation(
    UsageScenario Suggested,
    string Rationale,
    IReadOnlyList<string> Signals);
