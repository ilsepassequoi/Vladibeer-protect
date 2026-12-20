using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Pure ordering of an action plan's recommendations (spec fiche 28 — plan d'action
/// hiérarchisé). The rule engine emits recommendations in catalog order; this turns that into
/// a sensible <b>action order</b> for the user, without any opaque score (fiche 07/28). The
/// order is explainable, every criterion visible:
/// <list type="number">
///   <item>active items first, then those the user deferred, then those excluded;</item>
///   <item>no reboot before reboot;</item>
///   <item>no elevation before elevation;</item>
///   <item>lower risk before higher;</item>
///   <item>an automatic reversible change before a guided-only tip (a one-click,
///   undoable win comes first);</item>
///   <item>finally the rule id, so the order is fully deterministic.</item>
/// </list>
///
/// <para>This only reorders — it never drops, rewrites, or re-decides a recommendation, and it
/// changes nothing on the machine. Applying remains a separate, user-approved, privileged step.</para>
/// </summary>
public static class RecommendationPrioritizer
{
    /// <summary>Returns the recommendations in action order. Count and contents are preserved.</summary>
    public static IReadOnlyList<Recommendation> Order(IEnumerable<Recommendation> recommendations)
    {
        ArgumentNullException.ThrowIfNull(recommendations);
        return recommendations
            .OrderBy(DecisionRank)
            .ThenBy(r => r.RequiresReboot ? 1 : 0)
            .ThenBy(r => r.RequiresElevation ? 1 : 0)
            .ThenBy(r => (int)r.Risk)
            .ThenBy(r => r.Change is not null ? 0 : 1)
            .ThenBy(r => r.RuleId, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// The easy wins, in action order: active (not deferred or excluded), an automatic
    /// reversible change, no elevation, no reboot, and risk at most <see cref="RiskLevel.Low"/>.
    /// Useful for a "safe one-click" group in the UI.
    /// </summary>
    public static IReadOnlyList<Recommendation> QuickWins(IEnumerable<Recommendation> recommendations)
    {
        ArgumentNullException.ThrowIfNull(recommendations);
        return Order(recommendations.Where(IsQuickWin));
    }

    private static bool IsQuickWin(Recommendation r) =>
        r.Decision is not (PlanDecision.Deferred or PlanDecision.Excluded)
        && r.Change is not null
        && !r.RequiresElevation
        && !r.RequiresReboot
        && r.Risk <= RiskLevel.Low;

    private static int DecisionRank(Recommendation r) => r.Decision switch
    {
        PlanDecision.Excluded => 2,
        PlanDecision.Deferred => 1,
        _ => 0 // Proposed / Accepted are both "active"
    };
}
