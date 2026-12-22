using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Spec fiches 53/56 — NVIDIA latency guidance. When an NVIDIA GPU is present and the
/// profile is competitive/mixed, advises turning on NVIDIA Reflex in supported games and,
/// where a game has no Reflex option, setting the NVIDIA Control Panel "Mode faible latence"
/// to Ultra. Reflex trims the render queue and cuts click-to-photon latency, which matters
/// for competitive play. GUIDED only (<see cref="Recommendation.Change"/> = null): the app
/// does not drive NVAPI / the Control Panel, so it never changes this itself (honest "à
/// venir", fiche 00). Promises no FPS number. Pure logic, unit-tested.
/// </summary>
public sealed class NvidiaReflexAdvisorRule : IOptimizationRule
{
    public string Id => "GPU.NVIDIA_REFLEX_ADVICE";
    public int Version => 1;
    public string Title => "Activer NVIDIA Reflex / mode faible latence";

    public RuleResult Evaluate(RuleContext context)
    {
        if (context.Scenario is not (UsageScenario.Competitive or UsageScenario.Mixed))
            return RuleResult.NotApplicable("Proposé pour les profils compétition/mixte (fiche 56).");

        var nvidia = context.Inventory.Gpus.FirstOrDefault(g => g.IsNvidia);
        if (nvidia is null)
            return RuleResult.NotApplicable("Aucun GPU NVIDIA détecté.");

        var model = nvidia.Model.IsAvailable ? nvidia.Model.Value! : "GPU NVIDIA";

        var rec = new Recommendation
        {
            RuleId = Id,
            Title = "Activer NVIDIA Reflex dans les jeux qui le proposent",
            Explanation =
                "NVIDIA Reflex réduit la file d'attente de rendu et donc la latence du clic à l'image, " +
                "ce qui compte en compétitif. Activez « Reflex » (ou « Reflex + Boost ») dans les options " +
                "du jeu quand elles existent ; pour les jeux sans cette option, réglez « Mode faible latence » " +
                $"sur « Ultra » dans le Panneau de configuration NVIDIA. GPU détecté : {model}. " +
                "Réglage à faire dans le jeu ou le panneau NVIDIA — l'application ne le modifie pas elle-même.",
            ExpectedEffect = "Latence du clic à l'image souvent plus basse et plus régulière. Aucun nombre de FPS garanti.",
            Risk = RiskLevel.None,
            Prerequisites = new[] { "GPU NVIDIA détecté", "Profil compétition/mixte" },
            EvidenceSources = new[] { nvidia.Model.Source },
            RequiresElevation = false,
            RequiresReboot = false,
            RollbackPlan = "Désactiver Reflex dans le jeu, ou remettre « Mode faible latence » sur « Désactivé » " +
                           "dans le Panneau de configuration NVIDIA.",
            Change = null // guided: set in-game / NVIDIA Control Panel, not by the app
        };

        return new RuleResult { Applicable = true, Recommendation = rec };
    }
}
