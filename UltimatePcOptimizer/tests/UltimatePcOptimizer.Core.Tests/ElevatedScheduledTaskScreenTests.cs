using System;
using System.Collections.Generic;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ElevatedScheduledTaskScreenTests
{
    private static ElevatedChangeRequest TaskOp(string target, string ruleId = "rule")
        => new(ruleId, ChangeKind.ScheduledTaskEnabled, target, "Disabled", "backup-" + target);

    private static ElevatedChangeRequest ServiceOp(string target = "SysMain")
        => new("svc-rule", ChangeKind.ServiceStartType, target, "Manual", "backup-svc");

    private static ElevatedChangeRequest RegistryOp(string target = @"HKCU\Software\X")
        => new("reg-rule", ChangeKind.RegistryValue, target, "0", "backup-reg");

    private static ElevatedBatchRequest Batch(params ElevatedChangeRequest[] ops)
        => new(Guid.NewGuid(), ops);

    private const string SamplePath = @"\Microsoft\Windows\Defrag\ScheduledDefrag";

    [Fact]
    public void Default_list_is_empty_so_every_task_op_is_refused()
    {
        var screen = ElevatedScheduledTaskScreen.Screen(Batch(TaskOp(SamplePath)));
        Assert.Single(screen.Refused);
        Assert.False(screen.AllAccepted);
        Assert.Equal(ElevatedScreenDecision.RefuseUnsanctionedScheduledTask, screen.Screens[0].Decision);
    }

    [Fact]
    public void Non_task_operations_pass_through_untouched()
    {
        var screen = ElevatedScheduledTaskScreen.Screen(Batch(RegistryOp(), ServiceOp()));
        Assert.True(screen.AllAccepted);
        Assert.Equal(ElevatedScreenDecision.Accept, screen.Screens[0].Decision);
        Assert.Equal(ElevatedScreenDecision.Accept, screen.Screens[1].Decision);
    }

    [Fact]
    public void Sanctioned_task_is_accepted()
    {
        var sanctioned = new List<string> { SamplePath };
        var screen = ElevatedScheduledTaskScreen.Screen(Batch(TaskOp(SamplePath)), sanctioned);
        Assert.True(screen.AllAccepted);
        Assert.Equal(SamplePath, screen.Screens[0].MatchedKey);
    }

    [Theory]
    [InlineData(@"\microsoft\windows\defrag\scheduleddefrag")]
    [InlineData(@"  \Microsoft\Windows\Defrag\ScheduledDefrag  ")]
    public void Task_match_is_case_insensitive_and_trimmed(string target)
    {
        var sanctioned = new List<string> { SamplePath };
        var screen = ElevatedScheduledTaskScreen.Screen(Batch(TaskOp(target)), sanctioned);
        Assert.True(screen.AllAccepted);
    }

    [Fact]
    public void Unsanctioned_task_is_refused_even_when_list_has_others()
    {
        var sanctioned = new List<string> { SamplePath };
        var screen = ElevatedScheduledTaskScreen.Screen(
            Batch(TaskOp(@"\Microsoft\Windows\UpdateOrchestrator\Reboot")), sanctioned);
        Assert.Single(screen.Refused);
        Assert.Equal(ElevatedScreenDecision.RefuseUnsanctionedScheduledTask, screen.Screens[0].Decision);
    }

    [Fact]
    public void Mixed_batch_partitions_task_and_non_task()
    {
        var sanctioned = new List<string> { SamplePath };
        var batch = Batch(TaskOp(SamplePath), TaskOp(@"\Other\Task"), ServiceOp(), RegistryOp());
        var screen = ElevatedScheduledTaskScreen.Screen(batch, sanctioned);
        Assert.Equal(3, screen.Accepted.Count); // sanctioned task + service + registry
        Assert.Single(screen.Refused);          // the other task
    }

    [Fact]
    public void Confine_drops_refused_ops_and_keeps_session_and_schema()
    {
        var sanctioned = new List<string> { SamplePath };
        var batch = Batch(TaskOp(SamplePath), TaskOp(@"\Other\Task"));
        var confined = ElevatedScheduledTaskScreen.Confine(batch, sanctioned);
        Assert.Single(confined.Operations);
        Assert.Equal(SamplePath, confined.Operations[0].Target);
        Assert.Equal(batch.SessionId, confined.SessionId);
        Assert.Equal(batch.Schema, confined.Schema);
    }

    [Fact]
    public void Confine_with_default_empty_list_yields_no_task_ops()
    {
        var confined = ElevatedScheduledTaskScreen.Confine(Batch(TaskOp(SamplePath), RegistryOp()));
        Assert.Single(confined.Operations);                 // only the registry op survives
        Assert.Equal(ChangeKind.RegistryValue, confined.Operations[0].Kind);
    }

    [Fact]
    public void Empty_or_whitespace_target_task_op_is_refused()
    {
        var sanctioned = new List<string> { SamplePath };
        var screen = ElevatedScheduledTaskScreen.Screen(Batch(TaskOp("   ")), sanctioned);
        Assert.Single(screen.Refused);
    }
}
