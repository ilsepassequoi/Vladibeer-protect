namespace UltimatePcOptimizer.Core.Models;

/// <summary>
/// Confidence class for a finding (spec fiche 28: confirmé / probable / à vérifier / normal).
/// The spec forbids an arbitrary single "PC score" (fiche 07/28), so there is none here.
/// </summary>
public enum FindingStatus { Normal, ToVerify, Probable, Confirmed }

/// <summary>Why a finding matters, used only for ordering — not a numeric grade.</summary>
public enum FindingCategory { Security, Stability, Bottleneck, SafeTuning, Informational }

/// <summary>A single observation from the audit, traceable to its source data (fiche 28).</summary>
public sealed record AuditFinding(
    string Id,
    string Title,
    string Explanation,
    FindingStatus Status,
    FindingCategory Category,
    IReadOnlyList<string> EvidenceSources);

/// <summary>
/// The prioritised health report built from an inventory (fiche 28). It carries the
/// findings and the list of recommendations the user must approve before anything
/// is applied. Nothing in this object changes the system.
/// </summary>
public sealed record AuditReport(
    Guid AuditId,
    DateTimeOffset GeneratedAt,
    HardwareInventory Inventory,
    IReadOnlyList<AuditFinding> Findings,
    IReadOnlyList<Recommendation> Recommendations)
{
    /// <summary>
    /// The rule id → version map that produced this audit (spec fiche 12/03 :
    /// règles versionnées, audits reproductibles). Lets a result be traced back to the
    /// exact rule versions that ran. Empty when not stamped.
    /// </summary>
    public IReadOnlyDictionary<string, int> RuleVersions { get; init; } =
        new Dictionary<string, int>();

    /// <summary>
    /// The usage profile the audit ran under (spec fiche 02/18), as a label. Part of
    /// the reproducibility context: recommendations depend on the scenario. Stored as a
    /// string to keep Models independent of the Rules layer.
    /// </summary>
    public string ScenarioLabel { get; init; } = "";

    public IEnumerable<AuditFinding> OrderedFindings => Findings
        .OrderByDescending(f => f.Status)
        .ThenBy(f => f.Category);

    /// <summary>
    /// Recommendations hierarchised for action (spec fiche 28 : plan d'action
    /// hiérarchisé). Surfaces the safe, quick wins first — no reboot, no elevation,
    /// lowest risk, automatic-and-reversible before guided — so the user can act on the
    /// easy gains before the heavier ones. Deterministic (ties broken by rule id).
    /// </summary>
    public IEnumerable<Recommendation> OrderedRecommendations => Recommendations
        .OrderBy(r => r.RequiresReboot)                 // no reboot first
        .ThenBy(r => r.RequiresElevation)               // no elevation first
        .ThenBy(r => r.Change is null)                  // automatic & reversible before guided
        .ThenBy(r => (int)r.Risk)                       // None < Low < Medium < High
        .ThenBy(r => r.RuleId, StringComparer.Ordinal);
}
