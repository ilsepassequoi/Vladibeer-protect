using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Spec fiche 63 — detection of installed games. Produces an informational finding
/// listing what was detected, so per-game profiles (fiches 64–70) know what applies.
/// Read-only: it never touches game files or anti-cheat components (fiche 68). Per-game
/// profiles are not yet implemented and are honestly announced as "à venir" (fiche 00).
/// </summary>
public sealed class GameDetectionRule : IOptimizationRule
{
    public string Id => "GAME.DETECTION";
    public int Version => 1;
    public string Title => "Détection des jeux installés";

    public RuleResult Evaluate(RuleContext context)
    {
        var games = context.Inventory.DetectedGames;
        if (games.Count == 0)
            return RuleResult.NotApplicable("Aucun jeu connu détecté (catalogue limité).");

        var names = string.Join(", ", games.Select(g => g.Name));
        var finding = new AuditFinding(
            Id,
            $"{games.Count} jeu(x) détecté(s) : {names}",
            "Les profils d'optimisation par jeu (Fortnite, Valorant, …) s'appuieront sur cette " +
            "détection. Ils ne sont pas encore disponibles dans cette version et ne modifient " +
            "jamais les fichiers de jeu ni l'anti-cheat.",
            FindingStatus.Normal,
            FindingCategory.Informational,
            games.Select(g => g.DetectedVia).ToList());

        return new RuleResult { Applicable = true, Finding = finding };
    }
}
