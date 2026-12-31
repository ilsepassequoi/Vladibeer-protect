using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Spec fiche 65 — render-mode guidance. When a competitive/mixed profile is active and at
/// least one game is detected, advises exclusive fullscreen and disabling in-game V-Sync to
/// cut display latency and stutter. This is a GUIDED recommendation only: the settings live
/// inside each game, so the app never changes them automatically and <b>never touches game
/// files or anti-cheat</b> (fiche 68). Evidence-sourced from the detected games. Pure logic,
/// unit-tested. Promises no FPS number (avant-propos).
/// </summary>
public sealed class GameRenderModeRule : IOptimizationRule
{
    public string Id => "GAME.RENDER_MODE_ADVICE";
    public int Version => 1;
    public string Title => "Conseil de mode de rendu (plein écran exclusif)";

    /// <summary>At most this many game names are listed in the explanation/evidence.</summary>
    public const int MaxNamesListed = 3;

    public RuleResult Evaluate(RuleContext context)
    {
        if (context.Scenario is not (UsageScenario.Competitive or UsageScenario.Mixed))
            return RuleResult.NotApplicable("Proposé pour les profils compétition/mixte (fiche 65).");

        var games = context.Inventory.DetectedGames;
        if (games.Count == 0)
            return RuleResult.NotApplicable("Aucun jeu détecté : conseil de mode de rendu non pertinent.");

        var names = string.Join(", ", games.Take(MaxNamesListed).Select(g => g.Name));
        if (games.Count > MaxNamesListed) names += ", …";

        var rec = new Recommendation
        {
            RuleId = Id,
            Title = "Privilégier le plein écran exclusif en jeu",
            Explanation =
                "En plein écran exclusif, le jeu contourne le compositeur de bureau (DWM) : moins de latence " +
                "d'affichage et moins de saccades qu'en fenêtré ou sans bordure. Désactivez la V-Sync intégrée " +
                "au jeu et laissez G-SYNC/FreeSync et une limite de FPS gérer la régularité. " +
                $"Jeux concernés : {names}. Réglages à faire DANS le jeu — l'application ne modifie jamais les " +
                "fichiers de jeu ni l'anti-triche.",
            ExpectedEffect = "Latence d'affichage souvent plus basse et plus régulière. Aucun nombre de FPS garanti.",
            Risk = RiskLevel.None,
            Prerequisites = new[] { "Au moins un jeu détecté", "Profil compétition/mixte" },
            EvidenceSources = new[] { $"Jeux détectés : {names}" },
            RequiresElevation = false,
            RequiresReboot = false,
            RollbackPlan = "Rétablir le mode d'affichage et la V-Sync d'origine dans les options du jeu.",
            Change = null // guided: in-game settings only, never automated
        };

        return new RuleResult { Applicable = true, Recommendation = rec };
    }
}
