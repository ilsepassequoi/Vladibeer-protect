using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Spec fiche 32 — background applications. For competitive/mixed, proposes disabling
/// background activity of Store (UWP) apps for the current user when it is not already
/// disabled. Reversible single HKCU value, low risk, no elevation, no reboot. Only
/// reduces app background work; it does not touch classic desktop apps or services.
/// </summary>
public sealed class BackgroundAppsRule : IOptimizationRule
{
    public const string Target = TuningKeys.BackgroundAppsTarget;
    public string Id => "WIN.BACKGROUND_APPS";
    public int Version => 1;
    public string Title => "Limiter les applications en arrière-plan";

    public RuleResult Evaluate(RuleContext context)
    {
        if (context.Scenario is not (UsageScenario.Competitive or UsageScenario.Mixed))
            return RuleResult.NotApplicable("Proposé pour les profils compétition/mixte (fiche 32).");

        var current = context.Inventory.Tuning.Get(TuningKeys.BackgroundApps);
        if (current == "1")
            return RuleResult.NotApplicable("L'activité des applications en arrière-plan est déjà désactivée.");

        var rec = new Recommendation
        {
            RuleId = Id,
            Title = Title,
            Explanation =
                "Empêche les applications du Microsoft Store (UWP) de s'exécuter en arrière-plan pour votre " +
                "compte. N'affecte pas les logiciels de bureau classiques ni les services système.",
            ExpectedEffect = "Moins de tâches de fond pendant le jeu. Les notifications de certaines apps du Store peuvent être retardées.",
            Risk = RiskLevel.Low,
            Prerequisites = new[] { "Compte utilisateur courant (HKCU)" },
            EvidenceSources = new[] { "État actuel : " + (current ?? "non défini") },
            RequiresElevation = false,
            RequiresReboot = false,
            RollbackPlan = $"Restaurer {Target} à sa valeur d'origine depuis la sauvegarde (réactive les apps en arrière-plan).",
            Change = new PlannedChange
            {
                Kind = ChangeKind.RegistryValue,
                Target = Target,
                DesiredValue = "1", // 1 = background apps globally disabled for the user
                BackupKey = Target
            }
        };

        return new RuleResult { Applicable = true, Recommendation = rec };
    }
}
