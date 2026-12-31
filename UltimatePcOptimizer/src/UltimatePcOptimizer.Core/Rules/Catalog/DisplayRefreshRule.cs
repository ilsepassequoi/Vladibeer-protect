using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Spec fiche 23 — detects a display running below its advertised refresh rate
/// (e.g. a 240 Hz panel stuck at 60 Hz). This is a <b>guided</b> recommendation:
/// the spec forbids forcing an unannounced mode, so the app explains and links to
/// Windows display settings rather than changing the mode itself (fiche 01/23).
/// </summary>
public sealed class DisplayRefreshRule : IOptimizationRule
{
    public string Id => "DISPLAY.REFRESH_BELOW_CAPABILITY";
    public int Version => 1;
    public string Title => "Fréquence d'écran inférieure à sa capacité";

    public RuleResult Evaluate(RuleContext context)
    {
        var below = context.Inventory.Displays.FirstOrDefault(d => d.RunningBelowCapability);
        if (below is null)
            return RuleResult.NotApplicable("Aucun écran ne tourne sous sa fréquence annoncée, ou données EDID indisponibles.");

        var name = below.Name.IsAvailable ? below.Name.Value! : "Écran";
        var active = below.ActiveRefreshHz.Value;
        var max = below.MaxSupportedRefreshHz.Value;

        var finding = new AuditFinding(
            Id,
            $"{name} : {active} Hz actifs sur {max} Hz possibles",
            $"L'écran est capable de {max} Hz mais Windows l'utilise à {active} Hz. " +
            "Passer à la fréquence maximale améliore nettement la fluidité perçue.",
            FindingStatus.Confirmed,
            FindingCategory.SafeTuning,
            new[] { below.ActiveRefreshHz.Source, below.MaxSupportedRefreshHz.Source });

        var rec = new Recommendation
        {
            RuleId = Id,
            Title = $"Régler {name} sur {max} Hz",
            Explanation =
                "Windows affiche l'écran sous sa fréquence maximale. Ce réglage se fait dans " +
                "Paramètres > Système > Affichage > Affichage avancé.",
            ExpectedEffect = $"Fluidité perçue nettement meilleure (passage de {active} à {max} Hz).",
            Risk = RiskLevel.None,
            Prerequisites = new[] { "Écran et câble compatibles avec la fréquence visée" },
            EvidenceSources = new[] { below.ActiveRefreshHz.Source, below.MaxSupportedRefreshHz.Source },
            RequiresElevation = false,
            RequiresReboot = false,
            RollbackPlan = "Revenir à la fréquence précédente dans les paramètres d'affichage Windows.",
            // Null Change => guided procedure only (fiche 23: ne jamais forcer un mode non annoncé).
            Change = null
        };

        return new RuleResult { Applicable = true, Finding = finding, Recommendation = rec };
    }
}
