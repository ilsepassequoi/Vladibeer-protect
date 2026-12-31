using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Spec fiche 47 — SSD / TRIM. Flags when Windows TRIM (delete notifications) is
/// disabled, which lets an SSD slow down over time. Read-only finding plus a GUIDED
/// recommendation to re-enable it (an elevated system command, not an app change).
/// TRIM is a global NTFS setting, so this does not depend on per-disk SSD detection
/// (unreliable via WMI).
/// </summary>
public sealed class TrimStatusRule : IOptimizationRule
{
    public string Id => "STORAGE.TRIM";
    public int Version => 1;
    public string Title => "TRIM désactivé";

    public RuleResult Evaluate(RuleContext context)
    {
        var trimDisabled = context.Inventory.Tuning.Get(TuningKeys.TrimDisabled);
        if (trimDisabled is null)
            return RuleResult.NotApplicable("État TRIM non lisible.");
        if (trimDisabled != "1")
            return RuleResult.NotApplicable("TRIM est actif.");

        var finding = new AuditFinding(
            Id,
            "TRIM semble désactivé",
            "TRIM aide un SSD à conserver ses performances dans le temps. S'il est désactivé et que vous " +
            "avez un SSD, le réactiver est recommandé. (Sans effet, voire déconseillé, sur un disque dur.)",
            FindingStatus.Probable,
            FindingCategory.SafeTuning,
            new[] { "fsutil behavior query DisableDeleteNotify" });

        var rec = new Recommendation
        {
            RuleId = Id,
            Title = "Réactiver TRIM (si vous avez un SSD)",
            Explanation =
                "Dans une invite de commandes administrateur : « fsutil behavior set DisableDeleteNotify 0 ». " +
                "À ne faire que si votre disque système est un SSD.",
            ExpectedEffect = "Maintien des performances SSD dans le temps. Aucun gain de FPS immédiat.",
            Risk = RiskLevel.Low,
            Prerequisites = new[] { "Disque SSD", "Invite de commandes administrateur" },
            EvidenceSources = new[] { "fsutil behavior query DisableDeleteNotify" },
            RequiresElevation = true,
            RequiresReboot = false,
            RollbackPlan = "Revenir à l'état précédent avec « fsutil behavior set DisableDeleteNotify 1 ».",
            Change = null // guided: an elevated fsutil command, not an app-performed change
        };

        return new RuleResult { Applicable = true, Finding = finding, Recommendation = rec };
    }
}
