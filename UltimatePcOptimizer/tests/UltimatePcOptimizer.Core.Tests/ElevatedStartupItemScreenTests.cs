using System;
using System.Collections.Generic;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ElevatedStartupItemScreenTests
{
    private static ElevatedChangeRequest StartupOp(string target, string ruleId = "rule")
        => new(ruleId, ChangeKind.StartupItemEnabled, target, "Disabled", "backup-" + target);

    private static ElevatedChangeRequest TaskOp(string target = @"\Some\Task")
        => new("task-rule", ChangeKind.ScheduledTaskEnabled, target, "Disabled", "backup-task");

    private static ElevatedChangeRequest RegistryOp(string target = @"HKCU\Software\X")
        => new("reg-rule", ChangeKind.RegistryValue, target, "0", "backup-reg");

    private static ElevatedBatchRequest Batch(params ElevatedChangeRequest[] ops)
        => new(Guid.NewGuid(), ops);

    private const string SampleItem = "Spotify";

    [Fact]
    public void Default_list_is_empty_so_every_startup_op_is_refused()
    {
        var screen = ElevatedStartupItemScreen.Screen(Batch(StartupOp(SampleItem)));
        Assert.Single(screen.Refused);
        Assert.False(screen.AllAccepted);
        Assert.Equal(ElevatedScreenDecision.RefuseUnsanctionedStartupItem, screen.Screens[0].Decision);
    }

    [Fact]
    public void Non_startup_operations_pass_through_untouched()
    {
        var screen = ElevatedStartupItemScreen.Screen(Batch(RegistryOp(), TaskOp()));
        Assert.True(screen.AllAccepted);
        Assert.Equal(ElevatedScreenDecision.Accept, screen.Screens[0].Decision);
        Assert.Equal(ElevatedScreenDecision.Accept, screen.Screens[1].Decision);
    }

    [Fact]
    public void Sanctioned_startup_item_is_accepted()
    {
        var sanctioned = new List<string> { SampleItem };
        var screen = ElevatedStartupItemScreen.Screen(Batch(StartupOp(SampleItem)), sanctioned);
        Assert.True(screen.AllAccepted);
        Assert.Equal(SampleItem, screen.Screens[0].MatchedKey);
    }

    [Theory]
    [InlineData("spotify")]
    [InlineData("  Spotify  ")]
    [InlineData("SPOTIFY")]
    public void Startup_match_is_case_insensitive_and_trimmed(string target)
    {
        var sanctioned = new List<string> { SampleItem };
        var screen = ElevatedStartupItemScreen.Screen(Batch(StartupOp(target)), sanctioned);
        Assert.True(screen.AllAccepted);
    }

    [Fact]
    public void Unsanctioned_startup_item_is_refused_even_when_list_has_others()
    {
        var sanctioned = new List<string> { SampleItem };
        var screen = ElevatedStartupItemScreen.Screen(Batch(StartupOp("OneDrive")), sanctioned);
        Assert.Single(screen.Refused);
        Assert.Equal(ElevatedScreenDecision.RefuseUnsanctionedStartupItem, screen.Screens[0].Decision);
    }

    [Fact]
    public void Mixed_batch_partitions_startup_and_non_startup()
    {
        var sanctioned = new List<string> { SampleItem };
        var batch = Batch(StartupOp(SampleItem), StartupOp("OneDrive"), TaskOp(), RegistryOp());
        var screen = ElevatedStartupItemScreen.Screen(batch, sanctioned);
        Assert.Equal(3, screen.Accepted.Count); // sanctioned startup + task + registry
        Assert.Single(screen.Refused);          // OneDrive
    }

    [Fact]
    public void Confine_drops_refused_ops_and_keeps_session_and_schema()
    {
        var sanctioned = new List<string> { SampleItem };
        var batch = Batch(StartupOp(SampleItem), StartupOp("OneDrive"));
        var confined = ElevatedStartupItemScreen.Confine(batch, sanctioned);
        Assert.Single(confined.Operations);
        Assert.Equal(SampleItem, confined.Operations[0].Target);
        Assert.Equal(batch.SessionId, confined.SessionId);
        Assert.Equal(batch.Schema, confined.Schema);
    }

    [Fact]
    public void Confine_with_default_empty_list_yields_no_startup_ops()
    {
        var confined = ElevatedStartupItemScreen.Confine(Batch(StartupOp(SampleItem), RegistryOp()));
        Assert.Single(confined.Operations);                 // only the registry op survives
        Assert.Equal(ChangeKind.RegistryValue, confined.Operations[0].Kind);
    }

    [Fact]
    public void Empty_or_whitespace_target_startup_op_is_refused()
    {
        var sanctioned = new List<string> { SampleItem };
        var screen = ElevatedStartupItemScreen.Screen(Batch(StartupOp("   ")), sanctioned);
        Assert.Single(screen.Refused);
    }
}
