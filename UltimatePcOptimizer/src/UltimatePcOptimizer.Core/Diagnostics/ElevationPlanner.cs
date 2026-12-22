using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Splits an approved set of recommendations by the privilege their application needs
/// (spec fiche 10, least privilege). The app itself runs as <c>asInvoker</c>; this plan
/// lets it apply everything that needs no elevation in-process, and hand the rest to a
/// <b>single</b> elevated helper invocation — one UAC prompt at most, never one per change,
/// and never the whole app relaunched as administrator.
/// <para>
/// Defensive invariants, consistent with the rest of the engine: a recommendation the user
/// Excluded or Deferred is never applied (fiche 04), and a guided-only recommendation
/// (<see cref="Recommendation.Change"/> is null) is shown as manual steps, never counted as
/// something the app performs (fiche 01). Pure and unit-tested.
/// </para>
/// </summary>
public static class ElevationPlanner
{
    /// <param name="recommendations">The recommendations the user approved for this run.</param>
    public static ElevationPlan Plan(IEnumerable<Recommendation> recommendations)
    {
        if (recommendations is null) throw new ArgumentNullException(nameof(recommendations));

        var currentUser = new List<Recommendation>();
        var elevated = new List<Recommendation>();
        var guided = new List<Recommendation>();

        foreach (var rec in recommendations)
        {
            if (rec.Decision is PlanDecision.Excluded or PlanDecision.Deferred)
                continue; // never apply what the user set aside (fiche 04)

            if (rec.Change is null)
            {
                guided.Add(rec); // guided procedure only — the app can't do it automatically
                continue;
            }

            if (rec.RequiresElevation)
                elevated.Add(rec);
            else
                currentUser.Add(rec);
        }

        return new ElevationPlan(currentUser, elevated, guided);
    }
}

/// <summary>
/// How an approved set of recommendations is applied, partitioned by privilege (fiche 10).
/// </summary>
public sealed record ElevationPlan(
    IReadOnlyList<Recommendation> CurrentUserChanges,
    IReadOnlyList<Recommendation> ElevatedChanges,
    IReadOnlyList<Recommendation> GuidedOnly)
{
    /// <summary>True only when there is at least one change that needs admin rights.</summary>
    public bool RequiresElevation => ElevatedChanges.Count > 0;

    /// <summary>
    /// The number of UAC consent prompts this plan triggers: 0 when nothing needs admin,
    /// and <b>1</b> otherwise — all elevated changes are batched into a single prompt
    /// (the core promise of fiche 10), never one prompt per change.
    /// </summary>
    public int ElevationPromptCount => RequiresElevation ? 1 : 0;

    /// <summary>Total changes the app applies automatically (elevated + current-user).</summary>
    public int AutomaticCount => CurrentUserChanges.Count + ElevatedChanges.Count;

    /// <summary>True when any applied change asks for a reboot to take effect (fiche 04/06).</summary>
    public bool RequiresReboot =>
        CurrentUserChanges.Any(r => r.RequiresReboot) || ElevatedChanges.Any(r => r.RequiresReboot);
}
