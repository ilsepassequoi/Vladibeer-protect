using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Spec fiche 21 — memory configuration. Flags a single installed memory module, which
/// runs the RAM in single channel and roughly halves memory bandwidth versus a matched
/// pair in dual channel. This is a well-documented gaming bottleneck, especially on
/// systems using an integrated GPU / APU. GUIDED only
/// (<see cref="Recommendation.Change"/> = null): fitting a second module is a hardware
/// change the app cannot and must not perform. Honest — gains vary by game and no FPS
/// number is promised. Distinct from <c>MEM.PRESSURE</c> (free-memory pressure). Pure,
/// unit-tested.
/// </summary>
public sealed class MemoryChannelRule : IOptimizationRule
{
    public string Id => "MEM.SINGLE_CHANNEL";
    public int Version => 1;
    public string Title => "Mémoire en simple canal";

    public RuleResult Evaluate(RuleContext context)
    {
        var mem = context.Inventory.Memory;
        if (!mem.ModuleCount.IsAvailable)
            return RuleResult.NotApplicable("Nombre de modules mémoire non détecté.");

        var count = mem.ModuleCount.Value;
        if (count <= 0)
            return RuleResult.NotApplicable("Nombre de modules mémoire invalide.");
        if (count >= 2)
            return RuleResult.NotApplicable($"Mémoire sur plusieurs modules ({count}) : multi-canal possible.");

        var src = new[] { mem.ModuleCount.Source };

        var finding = new AuditFinding(
            Id,
            "Un seul module mémoire détecté (simple canal)",
            "Avec un seul module, la mémoire fonctionne en simple canal, soit environ deux fois moins de " +
            "bande passante qu'une paire identique en double canal. C'est un frein fréquent en jeu, surtout " +
            "avec un GPU intégré. Ajouter un second module identique active le double canal.",
            FindingStatus.Probable,
            FindingCategory.Bottleneck,
            src);

        var rec = new Recommendation
        {
            RuleId = Id,
            Title = "Passer la mémoire en double canal",
            Explanation =
                "Installez un second module mémoire identique (même capacité, de préférence même modèle) dans " +
                "le bon slot pour activer le double canal. Vérifiez d'abord qu'un slot est libre et consultez " +
                "le manuel de la carte mère pour l'emplacement. L'application ne modifie pas le matériel.",
            ExpectedEffect = "Bande passante mémoire accrue ; gains variables selon les jeux, souvent nets avec un GPU intégré. Aucun nombre de FPS garanti.",
            Risk = RiskLevel.None,
            Prerequisites = new[] { "Un slot mémoire libre", "Module identique recommandé" },
            EvidenceSources = src,
            RequiresElevation = false,
            RequiresReboot = false,
            RollbackPlan = "Retirer le module ajouté pour revenir à la configuration mémoire précédente.",
            Change = null // guided: hardware change, never performed by the app
        };

        return new RuleResult { Applicable = true, Finding = finding, Recommendation = rec };
    }
}
