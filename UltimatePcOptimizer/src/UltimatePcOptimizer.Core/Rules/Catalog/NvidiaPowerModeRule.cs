using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Spec fiches 53/55 — mode de gestion de l'alimentation du GPU NVIDIA. Distinct de la règle Reflex
/// (fiche 56, latence du rendu) : ici il s'agit de la montée en fréquence. Par défaut (« Optimal » /
/// « Adaptatif ») le GPU baisse sa fréquence au repos, ce qui peut ajouter de petits à-coups de
/// latence au moment des montées en charge. Pour les profils compétition/mixte, régler « Mode de
/// gestion de l'alimentation » sur « Préférer la performance maximale » maintient des fréquences
/// stables.
///
/// <para>GUIDÉ uniquement (<see cref="Recommendation.Change"/> = null) : l'application ne pilote pas
/// NVAPI / le Panneau de configuration NVIDIA, elle ne change donc rien elle-même (honnête « à venir »,
/// fiche 00). Coût réel assumé (consommation, chaleur, bruit ; sur portable à éviter sur batterie),
/// d'où un risque faible plutôt que nul. Ne promet aucun nombre de FPS. Logique pure, testée.</para>
/// </summary>
public sealed class NvidiaPowerModeRule : IOptimizationRule
{
    public string Id => "GPU.NVIDIA_POWER_MODE";
    public int Version => 1;
    public string Title => "Mode d'alimentation NVIDIA : préférer la performance maximale";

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
            Title = "Régler le mode d'alimentation NVIDIA sur « Préférer la performance maximale »",
            Explanation =
                "Par défaut, le mode de gestion de l'alimentation (« Optimal » / « Adaptatif ») laisse le GPU " +
                "réduire sa fréquence au repos ; en compétitif, cela peut provoquer de petits à-coups de latence " +
                "lors des montées en charge. Dans le Panneau de configuration NVIDIA, réglez « Mode de gestion de " +
                "l'alimentation » sur « Préférer la performance maximale » (globalement ou par jeu) pour maintenir " +
                $"des fréquences stables. GPU détecté : {model}. Réglage à faire dans le panneau NVIDIA — " +
                "l'application ne le modifie pas elle-même.",
            ExpectedEffect =
                "Fréquences GPU plus stables, moins d'à-coups de latence liés aux montées en charge. " +
                "Aucun nombre de FPS garanti ; augmente la consommation, la température et le bruit du ventilateur.",
            Risk = RiskLevel.Low,
            Prerequisites = new[] { "GPU NVIDIA détecté", "Profil compétition/mixte" },
            EvidenceSources = new[] { nvidia.Model.Source },
            RequiresElevation = false,
            RequiresReboot = false,
            RollbackPlan =
                "Remettre « Mode de gestion de l'alimentation » sur « Optimal » (ou « Normal ») dans le Panneau " +
                "de configuration NVIDIA ; sur un portable, préférer ce réglage par défaut sur batterie.",
            Change = null // guided: set in the NVIDIA Control Panel, not by the app
        };

        return new RuleResult { Applicable = true, Recommendation = rec };
    }
}
