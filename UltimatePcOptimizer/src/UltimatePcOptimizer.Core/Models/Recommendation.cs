namespace UltimatePcOptimizer.Core.Models;

/// <summary>Risk a change carries (spec fiche 12/28: every rule states its risk level).</summary>
public enum RiskLevel { None, Low, Medium, High }

/// <summary>
/// A proposed, reversible change. Per fiche 12 every recommendation names its
/// rule, evidence, expected effect, prerequisites, risk and how to roll back.
/// Per fiche 28 the user approves the plan before the first modification.
/// This object is a <b>proposal</b>; applying it is a separate, privileged step.
/// </summary>
public sealed record Recommendation
{
    public required string RuleId { get; init; }
    public required string Title { get; init; }
    public required string Explanation { get; init; }

    /// <summary>What the user should expect — honest, never a promised FPS number (avant-propos).</summary>
    public required string ExpectedEffect { get; init; }

    public RiskLevel Risk { get; init; } = RiskLevel.Low;

    /// <summary>Conditions that must hold for this to apply (hardware/driver/Windows/scenario).</summary>
    public IReadOnlyList<string> Prerequisites { get; init; } = Array.Empty<string>();

    /// <summary>Data points that justify the recommendation (fiche 12/28 traceability).</summary>
    public IReadOnlyList<string> EvidenceSources { get; init; } = Array.Empty<string>();

    /// <summary>True when applying needs UAC elevation (fiche 10).</summary>
    public bool RequiresElevation { get; init; }

    /// <summary>True when applying needs a reboot (fiche 06/04).</summary>
    public bool RequiresReboot { get; init; }

    /// <summary>Plain-language description of the exact revert procedure (fiche 12/101).</summary>
    public required string RollbackPlan { get; init; }

    /// <summary>
    /// The concrete, reversible change to perform if the user approves. Null means
    /// "guided procedure only" — the app can't do it automatically and must show
    /// steps instead of faking success (fiche 01: procédure guidée plutôt qu'une simulation).
    /// </summary>
    public PlannedChange? Change { get; init; }

    /// <summary>User decision state within the plan (fiche 04: defer / exclude / open).</summary>
    public PlanDecision Decision { get; set; } = PlanDecision.Proposed;
}

public enum PlanDecision { Proposed, Accepted, Deferred, Excluded }

/// <summary>
/// A declarative, reversible change. The engine never builds shell commands from
/// user text (fiche 09). A change knows the setting it touches, the new value and
/// enough to capture the prior value for backup/restore (fiche 99/100/101).
/// </summary>
public sealed record PlannedChange
{
    public required ChangeKind Kind { get; init; }
    /// <summary>e.g. registry path, service name, power-plan GUID — interpreted by the executor.</summary>
    public required string Target { get; init; }
    public required string DesiredValue { get; init; }
    /// <summary>Stable key the backup store uses to snapshot the current value before change.</summary>
    public required string BackupKey { get; init; }
}

public enum ChangeKind
{
    RegistryValue,
    ServiceStartType,
    StartupItemEnabled,
    PowerPlan,
    ScheduledTaskEnabled
}
