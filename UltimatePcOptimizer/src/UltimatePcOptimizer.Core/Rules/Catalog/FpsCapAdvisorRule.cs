using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Spec fiche 67 — FPS limit and regularity. For competitive/mixed, advises an FPS cap
/// derived from the display's refresh rate. This is a GUIDED recommendation: the cap is
/// set in-game, in RTSS or the NVIDIA Control Panel — the app never caps FPS itself and
/// promises no specific FPS number (avant-propos). Pure logic, fully unit-tested.
/// </summary>
public sealed class FpsCapAdvisorRule : IOptimizationRule
{
    public string Id => "GAME.FPS_CAP_ADVICE";
    public int Version => 1;
    public string Title => "Conseil de limite de FPS";

    /// <summary>Margin below refresh for a VRR-safe cap (keeps frames inside the G-SYNC/FreeSync window).</summary>
    public const int VrrMargin = 3;

    /// <summary>
    /// Suggested cap for a given refresh rate (Hz). Stays a few frames below the refresh
    /// so frametimes remain inside a variable-refresh window; never returns below 30.
    /// </summary>
    public static int SuggestCap(int refreshHz) => Math.Max(30, refreshHz - VrrMargin);

    public RuleResult Evaluate(RuleContext context)
    {
        if (context.Scenario is not (UsageScenario.Competitive or UsageScenario.Mixed))
            return RuleResult.NotApplicable("Proposé pour les profils compétition/mixte (fiche 67).");

        // Use the highest advertised refresh among displays, if known.
        var refresh = context.Inventory.Displays
            .Where(d => d.MaxSupportedRefreshHz.IsAvailable)
            .Select(d => d.MaxSupportedRefreshHz.Value)
            .DefaultIfEmpty(0)
            .Max();

        if (refresh <= 0)
            return RuleResult.NotApplicable("Fréquence d'écran maximale inconnue : pas de conseil de cap.");

        var cap = SuggestCap(refresh);

        var rec = new Recommendation
        {
            RuleId = Id,
            Title = $"Limiter les FPS autour de {cap}",
            Explanation =
                $"Sur un écran {refresh} Hz, limiter les FPS à ~{cap} (quelques images sous la fréquence) " +
                "garde les frametimes réguliers et, avec G-SYNC/FreeSync, maintient les images dans la " +
                "plage de rafraîchissement variable. À régler dans le jeu, RTSS ou le panneau NVIDIA.",
            ExpectedEffect = "Frametimes plus réguliers et latence plus constante. Aucun nombre de FPS garanti.",
            Risk = RiskLevel.None,
            Prerequisites = new[] { $"Écran détecté à {refresh} Hz" },
            EvidenceSources = new[] { "Fréquence d'écran détectée" },
            RequiresElevation = false,
            RequiresReboot = false,
            RollbackPlan = "Retirer la limite de FPS là où elle a été réglée (jeu / RTSS / panneau NVIDIA).",
            Change = null // guided: the app never sets an FPS cap itself
        };

        return new RuleResult { Applicable = true, Recommendation = rec };
    }
}
