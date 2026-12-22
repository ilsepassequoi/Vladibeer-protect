using System.Collections.Generic;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ElevationPlannerTests
{
    private static PlannedChange AnyChange(ChangeKind kind = ChangeKind.RegistryValue) =>
        new() { Kind = kind, Target = "T", DesiredValue = "1", BackupKey = "K" };

    private static Recommendation Rec(
        string id,
        bool requiresElevation = false,
        bool hasChange = true,
        bool requiresReboot = false,
        PlanDecision decision = PlanDecision.Accepted) => new()
    {
        RuleId = id,
        Title = id,
        Explanation = "e",
        ExpectedEffect = "f",
        RollbackPlan = "r",
        RequiresElevation = requiresElevation,
        RequiresReboot = requiresReboot,
        Change = hasChange ? AnyChange() : null,
        Decision = decision,
    };

    [Fact]
    public void Partitions_by_privilege_and_guided_only()
    {
        var plan = ElevationPlanner.Plan(new[]
        {
            Rec("hkcu", requiresElevation: false),
            Rec("hklm", requiresElevation: true),
            Rec("manual", hasChange: false, requiresElevation: true), // guided wins over elevation
        });

        Assert.Single(plan.CurrentUserChanges);
        Assert.Single(plan.ElevatedChanges);
        Assert.Single(plan.GuidedOnly);
        Assert.Equal("hkcu", plan.CurrentUserChanges[0].RuleId);
        Assert.Equal("hklm", plan.ElevatedChanges[0].RuleId);
        Assert.Equal("manual", plan.GuidedOnly[0].RuleId);
    }

    [Fact]
    public void Guided_only_is_never_counted_as_automatic()
    {
        var plan = ElevationPlanner.Plan(new[] { Rec("manual", hasChange: false) });

        Assert.Equal(0, plan.AutomaticCount);
        Assert.Single(plan.GuidedOnly);
        Assert.False(plan.RequiresElevation);
    }

    [Fact]
    public void Excluded_and_deferred_recommendations_are_skipped()
    {
        var plan = ElevationPlanner.Plan(new[]
        {
            Rec("excluded", requiresElevation: true, decision: PlanDecision.Excluded),
            Rec("deferred", requiresElevation: false, decision: PlanDecision.Deferred),
            Rec("kept", requiresElevation: false, decision: PlanDecision.Accepted),
        });

        Assert.Equal(1, plan.AutomaticCount);
        Assert.Equal("kept", plan.CurrentUserChanges[0].RuleId);
        Assert.Empty(plan.ElevatedChanges);
    }

    [Fact]
    public void Many_elevated_changes_still_produce_a_single_prompt()
    {
        var plan = ElevationPlanner.Plan(new[]
        {
            Rec("a", requiresElevation: true),
            Rec("b", requiresElevation: true),
            Rec("c", requiresElevation: true),
        });

        Assert.True(plan.RequiresElevation);
        Assert.Equal(1, plan.ElevationPromptCount); // fiche 10: batched, never one per change
        Assert.Equal(3, plan.ElevatedChanges.Count);
    }

    [Fact]
    public void Current_user_only_set_needs_no_prompt()
    {
        var plan = ElevationPlanner.Plan(new[]
        {
            Rec("a", requiresElevation: false),
            Rec("b", requiresElevation: false),
        });

        Assert.False(plan.RequiresElevation);
        Assert.Equal(0, plan.ElevationPromptCount);
        Assert.Equal(2, plan.AutomaticCount);
    }

    [Fact]
    public void Reboot_flag_aggregates_across_both_batches()
    {
        var noReboot = ElevationPlanner.Plan(new[] { Rec("a", requiresElevation: true) });
        Assert.False(noReboot.RequiresReboot);

        var withReboot = ElevationPlanner.Plan(new[]
        {
            Rec("a", requiresElevation: false),
            Rec("b", requiresElevation: true, requiresReboot: true),
        });
        Assert.True(withReboot.RequiresReboot);
    }

    [Fact]
    public void Empty_input_is_an_empty_plan()
    {
        var plan = ElevationPlanner.Plan(new List<Recommendation>());

        Assert.Equal(0, plan.AutomaticCount);
        Assert.False(plan.RequiresElevation);
        Assert.Equal(0, plan.ElevationPromptCount);
        Assert.False(plan.RequiresReboot);
        Assert.Empty(plan.GuidedOnly);
    }
}
