using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class IntegrityCheckAdvisorTests
{
    [Fact]
    public void Not_checked_recommends_the_initial_read_only_check()
    {
        var a = IntegrityCheckAdvisor.Advise(ComponentHealthState.NotChecked);
        Assert.Equal(IntegrityAction.RunInitialCheck, a.Action);
        Assert.Contains("lecture seule", a.Guidance, System.StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Healthy_needs_nothing()
    {
        var a = IntegrityCheckAdvisor.Advise(ComponentHealthState.Healthy);
        Assert.Equal(IntegrityAction.NothingNeeded, a.Action);
        Assert.Equal(IntegritySeverity.None, a.Severity);
    }

    [Fact]
    public void Repairable_points_to_restorehealth_and_warns()
    {
        var a = IntegrityCheckAdvisor.Advise(ComponentHealthState.Repairable);
        Assert.Equal(IntegrityAction.RepairWithDism, a.Action);
        Assert.Equal(IntegritySeverity.Warning, a.Severity);
        Assert.Contains("RestoreHealth", a.Guidance, System.StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Corrupt_is_serious_and_suggests_backup_first()
    {
        var a = IntegrityCheckAdvisor.Advise(ComponentHealthState.Corrupt);
        Assert.Equal(IntegrityAction.DeeperRepairNeeded, a.Action);
        Assert.Equal(IntegritySeverity.Serious, a.Severity);
        Assert.Contains("Sauvegarder", a.Guidance, System.StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Undetermined_recommends_a_recheck()
    {
        var a = IntegrityCheckAdvisor.Advise(ComponentHealthState.Undetermined);
        Assert.Equal(IntegrityAction.Recheck, a.Action);
    }

    [Fact]
    public void An_out_of_range_state_is_handled_prudently()
    {
        var a = IntegrityCheckAdvisor.Advise((ComponentHealthState)999);
        Assert.Equal(IntegrityAction.Recheck, a.Action);
    }

    [Theory]
    [InlineData(ComponentHealthState.NotChecked)]
    [InlineData(ComponentHealthState.Healthy)]
    [InlineData(ComponentHealthState.Repairable)]
    [InlineData(ComponentHealthState.Corrupt)]
    [InlineData(ComponentHealthState.Undetermined)]
    public void Never_promises_fps_and_never_claims_auto_execution(ComponentHealthState state)
    {
        var a = IntegrityCheckAdvisor.Advise(state);
        Assert.False(FpsClaimDetector.ContainsClaim(a.Guidance), a.Guidance);
        Assert.False(string.IsNullOrWhiteSpace(a.Guidance));
    }

    [Fact]
    public void Repair_actions_state_they_are_not_run_automatically()
    {
        foreach (var state in new[] { ComponentHealthState.Repairable, ComponentHealthState.Corrupt })
        {
            var a = IntegrityCheckAdvisor.Advise(state);
            Assert.Contains("automatiquement", a.Guidance, System.StringComparison.OrdinalIgnoreCase);
        }
    }
}
