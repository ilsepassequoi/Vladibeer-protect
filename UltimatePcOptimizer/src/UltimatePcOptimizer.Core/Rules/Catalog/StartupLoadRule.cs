using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Spec fiche 31 — startup applications. Flags a heavy startup load as a finding so
/// the user can review it, with a GUIDED recommendation (we never silently disable a
/// startup entry — the user decides which, in Task Manager / the Startup page).
/// </summary>
public sealed class StartupLoadRule : IOptimizationRule
{
    public string Id => "WIN.STARTUP_LOAD";
    public int Version => 1;
    public string Title => "Nombre d'applications au démarrage";

    /// <summary>Above this many enabled startup entries, raise a finding.</summary>
    public const int Threshold = 8;

    public RuleResult Evaluate(RuleContext context)
    {
        var enabled = context.Inventory.StartupItems.Count(s => s.Enabled);
        if (enabled < Threshold)
            return RuleResult.NotApplicable($"Charge de démarrage raisonnable ({enabled} élément(s)).");

        var finding = new AuditFinding(
            Id,
            $"{enabled} applications se lancent au démarrage",
            "Beaucoup d'applications au démarrage rallongent l'ouverture de session et occupent des " +
            "ressources en continu. Passez-les en revue et désactivez celles dont vous n'avez pas besoin.",
            FindingStatus.Probable,
            FindingCategory.SafeTuning,
            new[] { "Inventaire du démarrage (registre Run + dossier Démarrage)" });

        var rec = new Recommendation
        {
            RuleId = Id,
            Title = "Réduire les applications au démarrage",
            Explanation =
                "Désactivez au cas par cas les éléments inutiles dans la page Démarrage (ou le " +
                "Gestionnaire des tâches > Démarrage). Les composants système ne sont pas proposés.",
            ExpectedEffect = "Ouverture de session plus rapide, moins de tâches de fond.",
            Risk = RiskLevel.Low,
            Prerequisites = Array.Empty<string>(),
            EvidenceSources = new[] { "Inventaire du démarrage" },
            RequiresElevation = false,
            RequiresReboot = false,
            RollbackPlan = "Réactiver un élément depuis la même page si besoin.",
            Change = null // guided: the user chooses which entries to disable
        };

        return new RuleResult { Applicable = true, Finding = finding, Recommendation = rec };
    }
}
