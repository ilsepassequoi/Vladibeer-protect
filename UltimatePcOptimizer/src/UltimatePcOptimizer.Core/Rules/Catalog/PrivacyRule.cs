using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Spec fiche 38 — privacy and background. Reduces ONLY a non-essential setting: the
/// per-user advertising ID. Proposes turning it off when it is on. Reversible single
/// HKCU value, no elevation. Honest: this is a privacy choice, not a performance gain,
/// and it never touches security features (fiche 38 "réduire uniquement les aspects
/// non essentiels").
/// </summary>
public sealed class PrivacyRule : IOptimizationRule
{
    public const string Target = TuningKeys.AdvertisingIdTarget;
    public string Id => "WIN.PRIVACY_ADVERTISING_ID";
    public int Version => 1;
    public string Title => "Désactiver l'identifiant de publicité";

    public RuleResult Evaluate(RuleContext context)
    {
        var current = context.Inventory.Tuning.Get(TuningKeys.AdvertisingId);
        if (current == "0")
            return RuleResult.NotApplicable("L'identifiant de publicité est déjà désactivé.");

        var rec = new Recommendation
        {
            RuleId = Id,
            Title = Title,
            Explanation =
                "L'identifiant de publicité permet aux applications de personnaliser les publicités. " +
                "Le désactiver renforce la confidentialité. C'est un réglage non essentiel ; la sécurité " +
                "du système n'est pas concernée.",
            ExpectedEffect = "Meilleure confidentialité. Effet sur les performances négligeable — ce n'est pas un gain de FPS.",
            Risk = RiskLevel.Low,
            Prerequisites = new[] { "Compte utilisateur courant (HKCU)" },
            EvidenceSources = new[] { "État actuel : " + (current ?? "non défini") },
            RequiresElevation = false,
            RequiresReboot = false,
            RollbackPlan = $"Restaurer {Target} à sa valeur d'origine depuis la sauvegarde (réactive l'identifiant de publicité).",
            Change = new PlannedChange
            {
                Kind = ChangeKind.RegistryValue,
                Target = Target,
                DesiredValue = "0", // 0 = advertising ID disabled
                BackupKey = Target
            }
        };

        return new RuleResult { Applicable = true, Recommendation = rec };
    }
}
