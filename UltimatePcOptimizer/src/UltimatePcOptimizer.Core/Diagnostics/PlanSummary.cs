using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// At-a-glance summary of an audit's action plan (spec fiche 28: plan d'action
/// hiérarchisé). Pure, derived from the report — no opaque global score (fiche 07/28),
/// just honest counts the user can scan. Unit-tested.
/// </summary>
public sealed record PlanSummary(
    int Total,
    int Automatic,   // reversible changes the app can apply
    int Guided,      // procedure-only (no automatic change)
    int Excluded,    // set aside by the user
    int RiskNone,
    int RiskLow,
    int RiskMedium,
    int RiskHigh,
    int NeedElevation,
    int NeedReboot)
{
    public static PlanSummary From(AuditReport report)
    {
        var recs = report.Recommendations;
        return new PlanSummary(
            Total: recs.Count,
            Automatic: recs.Count(r => r.Change is not null),
            Guided: recs.Count(r => r.Change is null),
            Excluded: recs.Count(r => r.Decision == PlanDecision.Excluded),
            RiskNone: recs.Count(r => r.Risk == RiskLevel.None),
            RiskLow: recs.Count(r => r.Risk == RiskLevel.Low),
            RiskMedium: recs.Count(r => r.Risk == RiskLevel.Medium),
            RiskHigh: recs.Count(r => r.Risk == RiskLevel.High),
            NeedElevation: recs.Count(r => r.RequiresElevation),
            NeedReboot: recs.Count(r => r.RequiresReboot));
    }

    /// <summary>One-line, honest summary for the UI.</summary>
    public string OneLine =>
        $"{Total} recommandation(s) : {Automatic} automatique(s) réversible(s), {Guided} guidée(s)" +
        (Excluded > 0 ? $", {Excluded} exclue(s)" : "") +
        $" · risque faible {RiskLow}, moyen {RiskMedium}, élevé {RiskHigh}" +
        (NeedElevation > 0 ? $" · {NeedElevation} avec élévation" : "") +
        (NeedReboot > 0 ? $" · {NeedReboot} avec redémarrage" : "");
}
