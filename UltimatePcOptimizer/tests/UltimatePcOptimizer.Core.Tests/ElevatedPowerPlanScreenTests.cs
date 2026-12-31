using System;
using System.Collections.Generic;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ElevatedPowerPlanScreenTests
{
    private static ElevatedChangeRequest PowerOp(string target, string ruleId = "rule")
        => new(ruleId, ChangeKind.PowerPlan, target, "active", "backup-power");

    private static ElevatedChangeRequest StartupOp(string target = "Spotify")
        => new("startup-rule", ChangeKind.StartupItemEnabled, target, "Disabled", "backup-startup");

    private static ElevatedChangeRequest RegistryOp(string target = @"HKCU\Software\X")
        => new("reg-rule", ChangeKind.RegistryValue, target, "0", "backup-reg");

    private static ElevatedBatchRequest Batch(params ElevatedChangeRequest[] ops)
        => new(Guid.NewGuid(), ops);

    // GUID du plan « Hautes performances » de Windows, à titre d'exemple.
    private const string HighPerf = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";

    [Fact]
    public void Default_list_is_empty_so_every_power_op_is_refused()
    {
        var screen = ElevatedPowerPlanScreen.Screen(Batch(PowerOp(HighPerf)));
        Assert.Single(screen.Refused);
        Assert.False(screen.AllAccepted);
        Assert.Equal(ElevatedScreenDecision.RefuseUnsanctionedPowerPlan, screen.Screens[0].Decision);
    }

    [Fact]
    public void Non_power_operations_pass_through_untouched()
    {
        var screen = ElevatedPowerPlanScreen.Screen(Batch(RegistryOp(), StartupOp()));
        Assert.True(screen.AllAccepted);
        Assert.Equal(ElevatedScreenDecision.Accept, screen.Screens[0].Decision);
        Assert.Equal(ElevatedScreenDecision.Accept, screen.Screens[1].Decision);
    }

    [Fact]
    public void Sanctioned_power_plan_is_accepted()
    {
        var sanctioned = new List<string> { HighPerf };
        var screen = ElevatedPowerPlanScreen.Screen(Batch(PowerOp(HighPerf)), sanctioned);
        Assert.True(screen.AllAccepted);
        Assert.Equal(HighPerf, screen.Screens[0].MatchedKey);
    }

    [Theory]
    [InlineData("8C5E7FDA-E8BF-4A96-9A85-A6E23A8C635C")]
    [InlineData("  8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c  ")]
    public void Power_match_is_case_insensitive_and_trimmed(string target)
    {
        var sanctioned = new List<string> { HighPerf };
        var screen = ElevatedPowerPlanScreen.Screen(Batch(PowerOp(target)), sanctioned);
        Assert.True(screen.AllAccepted);
    }

    [Fact]
    public void Unsanctioned_power_plan_is_refused_even_when_list_has_others()
    {
        var sanctioned = new List<string> { HighPerf };
        var screen = ElevatedPowerPlanScreen.Screen(
            Batch(PowerOp("381b4222-f694-41f0-9685-ff5bb260df2e")), sanctioned); // Équilibré
        Assert.Single(screen.Refused);
        Assert.Equal(ElevatedScreenDecision.RefuseUnsanctionedPowerPlan, screen.Screens[0].Decision);
    }

    [Fact]
    public void Mixed_batch_partitions_power_and_non_power()
    {
        var sanctioned = new List<string> { HighPerf };
        var batch = Batch(PowerOp(HighPerf), PowerOp("other-plan"), StartupOp(), RegistryOp());
        var screen = ElevatedPowerPlanScreen.Screen(batch, sanctioned);
        Assert.Equal(3, screen.Accepted.Count); // sanctioned plan + startup + registry
        Assert.Single(screen.Refused);          // other-plan
    }

    [Fact]
    public void Confine_drops_refused_ops_and_keeps_session_and_schema()
    {
        var sanctioned = new List<string> { HighPerf };
        var batch = Batch(PowerOp(HighPerf), PowerOp("other-plan"));
        var confined = ElevatedPowerPlanScreen.Confine(batch, sanctioned);
        Assert.Single(confined.Operations);
        Assert.Equal(HighPerf, confined.Operations[0].Target);
        Assert.Equal(batch.SessionId, confined.SessionId);
        Assert.Equal(batch.Schema, confined.Schema);
    }

    [Fact]
    public void Confine_with_default_empty_list_yields_no_power_ops()
    {
        var confined = ElevatedPowerPlanScreen.Confine(Batch(PowerOp(HighPerf), RegistryOp()));
        Assert.Single(confined.Operations);                 // only the registry op survives
        Assert.Equal(ChangeKind.RegistryValue, confined.Operations[0].Kind);
    }

    [Fact]
    public void Empty_or_whitespace_target_power_op_is_refused()
    {
        var sanctioned = new List<string> { HighPerf };
        var screen = ElevatedPowerPlanScreen.Screen(Batch(PowerOp("   ")), sanctioned);
        Assert.Single(screen.Refused);
    }
}
