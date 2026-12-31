using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Spec fiches 20/61 — old GPU driver. Flags a GPU driver older than a year as worth
/// reviewing, with a GUIDED recommendation to check the vendor's official page. Per
/// fiche 20, it NEVER forces a driver update automatically. Age is measured against the
/// audit timestamp (deterministic, so the rule stays pure and unit-testable).
/// </summary>
public sealed class GpuDriverAgeRule : IOptimizationRule
{
    public string Id => "GPU.DRIVER_AGE";
    public int Version => 1;
    public string Title => "Pilote GPU ancien";

    public const double OldThresholdDays = 365;

    public RuleResult Evaluate(RuleContext context)
    {
        var now = context.Inventory.CapturedAt;

        foreach (var gpu in context.Inventory.Gpus)
        {
            if (!gpu.DriverDate.IsAvailable) continue;
            var ageDays = (now - gpu.DriverDate.Value).TotalDays;
            if (ageDays < OldThresholdDays) continue;

            var model = gpu.Model.IsAvailable ? gpu.Model.Value! : "GPU";
            var months = (int)(ageDays / 30);
            var vendorHint = gpu.IsNvidia ? "NVIDIA" :
                (gpu.Manufacturer.Value ?? "").Contains("AMD", StringComparison.OrdinalIgnoreCase) ? "AMD" :
                (gpu.Manufacturer.Value ?? "").Contains("Intel", StringComparison.OrdinalIgnoreCase) ? "Intel" : "le constructeur";

            var finding = new AuditFinding(
                Id,
                $"{model} : pilote ancien (~{months} mois)",
                "Un pilote graphique ancien peut manquer d'optimisations et de corrections. " +
                $"Vérifiez une version plus récente sur le site officiel de {vendorHint}. " +
                "La mise à jour n'est jamais imposée automatiquement.",
                FindingStatus.ToVerify,
                FindingCategory.SafeTuning,
                new[] { gpu.DriverDate.Source, gpu.Model.Source });

            var rec = new Recommendation
            {
                RuleId = Id,
                Title = $"Vérifier une mise à jour du pilote {vendorHint}",
                Explanation =
                    $"Téléchargez le dernier pilote depuis le site officiel de {vendorHint}. " +
                    "Une installation propre est recommandée, mais reste à votre main.",
                ExpectedEffect = "Corrections et optimisations récentes possibles. Aucun gain de FPS garanti.",
                Risk = RiskLevel.Low,
                Prerequisites = new[] { "Téléchargement depuis la source officielle du constructeur" },
                EvidenceSources = new[] { gpu.DriverDate.Source },
                RequiresElevation = false,
                RequiresReboot = false,
                RollbackPlan = "Les pilotes permettent généralement de revenir à la version précédente (DDU ou restauration du pilote).",
                Change = null // guided: never auto-updates a driver (fiche 20)
            };

            return new RuleResult { Applicable = true, Finding = finding, Recommendation = rec };
        }

        return RuleResult.NotApplicable("Aucun pilote GPU daté de plus d'un an (ou date indisponible).");
    }
}
