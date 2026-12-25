using System;
using System.Collections.Generic;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ElevatedServiceScreenTests
{
    private static ElevatedChangeRequest ServiceOp(string target, string ruleId = "rule")
        => new(ruleId, ChangeKind.ServiceStartType, target, "Manual", "backup-" + target);

    private static ElevatedChangeRequest RegistryOp(string target = @"HKCU\Software\X")
        => new("reg-rule", ChangeKind.RegistryValue, target, "0", "backup-reg");

    private static ElevatedBatchRequest Batch(params ElevatedChangeRequest[] ops)
        => new(Guid.NewGuid(), ops);

    [Fact]
    public void Default_list_is_empty_so_every_service_op_is_refused()
    {
        var screen = ElevatedServiceScreen.Screen(Batch(ServiceOp("SysMain")));
        Assert.True(screen.Refused.Count == 1);
        Assert.False(screen.AllAccepted);
        Assert.Equal(ElevatedScreenDecision.RefuseUnsanctionedService, screen.Screens[0].Decision);
    }

    [Fact]
    public void Non_service_operations_pass_through_untouched()
    {
        var screen = ElevatedServiceScreen.Screen(Batch(RegistryOp()));
        Assert.True(screen.AllAccepted);
        Assert.Equal(ElevatedScreenDecision.Accept, screen.Screens[0].Decision);
    }

    [Fact]
    public void Sanctioned_service_is_accepted()
    {
        var sanctioned = new List<string> { "SysMain" };
        var screen = ElevatedServiceScreen.Screen(Batch(ServiceOp("SysMain")), sanctioned);
        Assert.True(screen.AnyAccepted);
        Assert.True(screen.AllAccepted);
        Assert.Equal("SysMain", screen.Screens[0].MatchedKey);
    }

    [Theory]
    [InlineData("sysmain")]
    [InlineData("  SysMain  ")]
    [InlineData("SYSMAIN")]
    public void Service_match_is_case_insensitive_and_trimmed(string target)
    {
        var sanctioned = new List<string> { "SysMain" };
        var screen = ElevatedServiceScreen.Screen(Batch(ServiceOp(target)), sanctioned);
        Assert.True(screen.AllAccepted);
    }

    [Fact]
    public void Unsanctioned_service_is_refused_even_when_list_has_others()
    {
        var sanctioned = new List<string> { "SysMain" };
        var screen = ElevatedServiceScreen.Screen(Batch(ServiceOp("WinDefend")), sanctioned);
        Assert.Single(screen.Refused);
        Assert.Equal(ElevatedScreenDecision.RefuseUnsanctionedService, screen.Screens[0].Decision);
    }

    [Fact]
    public void Mixed_batch_partitions_service_and_non_service()
    {
        var sanctioned = new List<string> { "SysMain" };
        var batch = Batch(ServiceOp("SysMain"), ServiceOp("WinDefend"), RegistryOp());
        var screen = ElevatedServiceScreen.Screen(batch, sanctioned);
        Assert.Equal(2, screen.Accepted.Count); // SysMain + registry
        Assert.Single(screen.Refused);          // WinDefend
    }

    [Fact]
    public void Confine_drops_refused_ops_and_keeps_session_and_schema()
    {
        var sanctioned = new List<string> { "SysMain" };
        var batch = Batch(ServiceOp("SysMain"), ServiceOp("WinDefend"));
        var confined = ElevatedServiceScreen.Confine(batch, sanctioned);
        Assert.Single(confined.Operations);
        Assert.Equal("SysMain", confined.Operations[0].Target);
        Assert.Equal(batch.SessionId, confined.SessionId);
        Assert.Equal(batch.Schema, confined.Schema);
    }

    [Fact]
    public void Confine_with_default_empty_list_yields_no_service_ops()
    {
        var confined = ElevatedServiceScreen.Confine(Batch(ServiceOp("SysMain"), RegistryOp()));
        Assert.Single(confined.Operations);                 // only the registry op survives
        Assert.Equal(ChangeKind.RegistryValue, confined.Operations[0].Kind);
    }

    [Fact]
    public void Empty_or_whitespace_target_service_op_is_refused()
    {
        var sanctioned = new List<string> { "SysMain" };
        var screen = ElevatedServiceScreen.Screen(Batch(ServiceOp("   ")), sanctioned);
        Assert.Single(screen.Refused);
    }
}
