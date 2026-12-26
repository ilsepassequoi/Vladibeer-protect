using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// A compact, serialisable snapshot of an audit's conclusions (spec fiche 95), kept
/// so later audits can be compared across sessions without storing the whole inventory.
/// Holds only the findings and the recommendation count — no personal data.
/// </summary>
public sealed record AuditSummary(
    Guid AuditId,
    DateTimeOffset GeneratedAt,
    IReadOnlyList<AuditFinding> Findings,
    int RecommendationCount)
{
    /// <summary>
    /// The profile the audit ran under (spec fiche 03: only equivalent scenarios should
    /// be compared). Empty for older summaries written before this was recorded.
    /// </summary>
    public string ScenarioLabel { get; init; } = "";

    public static AuditSummary From(AuditReport report) =>
        new(report.AuditId, report.GeneratedAt, report.Findings.ToList(), report.Recommendations.Count)
        {
            ScenarioLabel = report.ScenarioLabel
        };
}
