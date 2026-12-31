using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Spec fiche 38 — privacy and background, non-essential settings only. Windows tracks which
/// applications you launch to personalise the Start menu and search results
/// (<c>Start_TrackProgs</c>). This rule proposes turning that tracking off when it is on.
/// Reversible single HKCU value, no elevation. Honest: this is a privacy choice, not a
/// performance gain, and it never touches a security feature (fiche 38 "réduire uniquement
/// les aspects non essentiels").
/// </summary>
public sealed class AppLaunchTrackingRule : IOptimizationRule
{
    public const string Target = TuningKeys.AppLaunchTrackingTarget;
    public string Id => "WIN.PRIVACY_APP_LAUNCH_TRACKING";
    public int Version => 1;
    public string Title => "Désactiver le suivi des lancements d'applications";

    public RuleResult Evaluate(RuleContext context)
    {
        var current = context.Inventory.Tuning.Get(TuningKeys.AppLaunchTracking);
        if (current == "0")
            return RuleResult.NotApplicable("Le suivi des lancements d'applications est déjà désactivé.");

        var rec = new Recommendation
        {
            RuleId = Id,
            Title = Title,
            Explanation =
                "Windows enregistre les applications que vous lancez pour personnaliser le menu " +
                "Démarrer et les résultats de recherche. Le désactiver renforce la confidentialité. " +
                "C'est un réglage non essentiel ; la sécurité du système n'est pas concernée.",
            ExpectedEffect =
                "Meilleure confidentialité et un peu moins de suivi en arrière-plan. Effet sur les " +
                "performances négligeable — ce n'est pas un gain de FPS.",
            Risk = RiskLevel.Low,
            Prerequisites = new[] { "Compte utilisateur courant (HKCU)" },
            EvidenceSources = new[] { "État actuel : " + (current ?? "non défini") },
            RequiresElevation = false,
            RequiresReboot = false,
            RollbackPlan =
                $"Restaurer {Target} à sa valeur d'origine depuis la sauvegarde (réactive le suivi " +
                "des lancements d'applications).",
            Change = new PlannedChange
            {
                Kind = ChangeKind.RegistryValue,
                Target = Target,
                DesiredValue = "0", // 0 = app-launch tracking disabled
                BackupKey = Target
            }
        };

        return new RuleResult { Applicable = true, Recommendation = rec };
    }
}
