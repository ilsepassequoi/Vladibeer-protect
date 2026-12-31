using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules.Catalog;

/// <summary>
/// Spec fiches 26/33 — service management policy. Flags THIRD-PARTY services set to
/// start automatically but currently stopped: often leftovers worth reviewing. It is a
/// GUIDED recommendation only — the app never disables a service automatically, never
/// touches Microsoft/driver/security services, and shows that consequences must be
/// understood first (fiche 26: "ne jamais proposer de désactivation sans expliquer").
/// </summary>
public sealed class ServicePolicyRule : IOptimizationRule
{
    public string Id => "WIN.SERVICE_POLICY";
    public int Version => 1;
    public string Title => "Services tiers en démarrage automatique mais arrêtés";

    /// <summary>Only surface when at least this many candidates exist (avoid noise).</summary>
    public const int MinCandidates = 1;

    public static bool IsReviewCandidate(ServiceEntry s) =>
        s.Owner == ServiceOwner.ThirdParty
        && s.StartType.Contains("Auto", StringComparison.OrdinalIgnoreCase)
        && s.Status.Contains("Stop", StringComparison.OrdinalIgnoreCase);

    public RuleResult Evaluate(RuleContext context)
    {
        var candidates = context.Inventory.Services.Where(IsReviewCandidate).ToList();
        if (candidates.Count < MinCandidates)
            return RuleResult.NotApplicable("Aucun service tiers en démarrage auto mais arrêté.");

        var sample = string.Join(", ", candidates.Take(5).Select(s => s.DisplayName));
        var finding = new AuditFinding(
            Id,
            $"{candidates.Count} service(s) tiers en démarrage auto mais arrêté(s)",
            $"Exemples : {sample}. Ces services démarrent automatiquement mais ne tournent pas actuellement ; " +
            "certains sont des reliquats d'installations. À examiner au cas par cas — les composants Microsoft, " +
            "pilotes et sécurité ne sont jamais proposés, et il faut comprendre les dépendances avant d'agir.",
            FindingStatus.ToVerify,
            FindingCategory.SafeTuning,
            new[] { "Inventaire des services (Win32_Service)" });

        var rec = new Recommendation
        {
            RuleId = Id,
            Title = "Examiner les services tiers en démarrage auto",
            Explanation =
                "Passez ces services en revue dans services.msc. Pour en passer un de « Automatique » à " +
                "« Manuel », vérifiez d'abord qu'aucune application dont vous avez besoin n'en dépend.",
            ExpectedEffect = "Ouverture de session potentiellement plus légère si des reliquats existent.",
            Risk = RiskLevel.Medium,
            Prerequisites = new[] { "Comprendre les dépendances du service avant tout changement" },
            EvidenceSources = new[] { "Inventaire des services" },
            RequiresElevation = true,
            RequiresReboot = false,
            RollbackPlan = "Remettre le type de démarrage d'origine du service dans services.msc.",
            Change = null // guided only: never auto-disables a service (fiche 26)
        };

        return new RuleResult { Applicable = true, Finding = finding, Recommendation = rec };
    }
}
