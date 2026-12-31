using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Rules;

/// <summary>
/// Context a rule sees. It is read-only: a rule inspects the inventory and the
/// detected scenario and returns findings/recommendations. It cannot mutate state.
/// </summary>
public sealed record RuleContext(HardwareInventory Inventory, UsageScenario Scenario);

/// <summary>Spec fiche 02 scenarios. Rules may be conditional on this.</summary>
public enum UsageScenario { General, Competitive, Streaming, Mixed }

/// <summary>Outcome of evaluating one rule against one context.</summary>
public sealed record RuleResult
{
    /// <summary>True when the rule's applicability conditions are met (fiche 12).</summary>
    public bool Applicable { get; init; }

    /// <summary>Observation to surface in the report, if any.</summary>
    public AuditFinding? Finding { get; init; }

    /// <summary>Proposed change, if any. Only produced when <see cref="Applicable"/>.</summary>
    public Recommendation? Recommendation { get; init; }

    /// <summary>Extra recommendations when one rule yields several (e.g. one per detected game).</summary>
    public IReadOnlyList<Recommendation> ExtraRecommendations { get; init; } = Array.Empty<Recommendation>();

    /// <summary>Why the rule did not apply — shown instead of hiding the check (fiche 12).</summary>
    public string? NotApplicableReason { get; init; }

    public static RuleResult NotApplicable(string reason) =>
        new() { Applicable = false, NotApplicableReason = reason };
}

/// <summary>
/// A single, versioned, testable optimization rule (spec fiche 12). A rule states
/// its id, risk, the effect it expects and how to revert, and it refuses to apply
/// a change when the required conditions are not verified.
/// </summary>
public interface IOptimizationRule
{
    /// <summary>Stable identifier, e.g. "WIN.GAME_MODE". Used for traceability and tests.</summary>
    string Id { get; }

    /// <summary>Monotonic rule version so audits remain reproducible across releases.</summary>
    int Version { get; }

    string Title { get; }

    /// <summary>Evaluate against the context. Must be pure and side-effect free.</summary>
    RuleResult Evaluate(RuleContext context);
}
