using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Difference between two audits (spec fiche 95: comparaison avant/après).</summary>
public sealed record AuditComparison(
    Guid BeforeId,
    Guid AfterId,
    IReadOnlyList<AuditFinding> Resolved,   // present before, gone after
    IReadOnlyList<AuditFinding> New,        // absent before, present after
    IReadOnlyList<string> StillPresent,     // finding ids in both
    int RecommendationCountBefore,
    int RecommendationCountAfter)
{
    public bool ImprovedOnPaper => Resolved.Count > New.Count;
}

/// <summary>
/// Compares two <see cref="AuditReport"/> by finding id (spec fiche 95). It reports
/// what a change resolved vs introduced, WITHOUT claiming a performance gain — proving
/// FPS gains needs reproducible benchmarks (fiche 03), which this comparison is not.
/// </summary>
public static class AuditComparer
{
    public static AuditComparison Compare(AuditReport before, AuditReport after)
    {
        var beforeById = before.Findings.ToDictionary(f => f.Id, f => f);
        var afterById = after.Findings.ToDictionary(f => f.Id, f => f);

        var resolved = beforeById.Keys.Except(afterById.Keys).Select(id => beforeById[id]).ToList();
        var added = afterById.Keys.Except(beforeById.Keys).Select(id => afterById[id]).ToList();
        var still = beforeById.Keys.Intersect(afterById.Keys).ToList();

        return new AuditComparison(
            before.AuditId, after.AuditId,
            resolved, added, still,
            before.Recommendations.Count, after.Recommendations.Count);
    }
}
