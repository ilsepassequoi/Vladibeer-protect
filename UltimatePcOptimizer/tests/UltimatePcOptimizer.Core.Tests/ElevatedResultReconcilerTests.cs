using System;
using System.Linq;
using UltimatePcOptimizer.Core.Abstractions;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ElevatedResultReconcilerTests
{
    private static ElevatedChangeRequest Op(string ruleId) =>
        new(ruleId, ChangeKind.RegistryValue, @"HKLM\" + ruleId, "1", "bk-" + ruleId);

    private static ElevatedBatchRequest Request(params string[] ruleIds) =>
        new(Guid.NewGuid(), ruleIds.Select(Op).ToList());

    private static ElevatedChangeResult Res(string ruleId, ChangeOutcome outcome) =>
        new(ruleId, outcome, outcome.ToString(), "tok-" + ruleId);

    [Fact]
    public void Matches_reported_outcomes_to_requested_ops()
    {
        var req = Request("R1", "R2");
        var result = new ElevatedBatchResult(new[]
        {
            Res("R1", ChangeOutcome.Applied),
            Res("R2", ChangeOutcome.AlreadyAtDesiredValue)
        });

        var rec = ElevatedResultReconciler.Reconcile(req, result);

        Assert.Equal(2, rec.AppliedCount);
        Assert.Equal(0, rec.FailedCount);
        Assert.Equal(0, rec.NotReportedCount);
        Assert.True(rec.AllApplied);
        Assert.False(rec.SchemaMismatch);
        Assert.Equal("tok-R1", rec.Ops[0].BackupToken);
    }

    [Fact]
    public void Flags_not_reported_operations_as_not_applied()
    {
        var req = Request("R1", "R2");
        var result = new ElevatedBatchResult(new[] { Res("R1", ChangeOutcome.Applied) });

        var rec = ElevatedResultReconciler.Reconcile(req, result);

        Assert.Equal(1, rec.NotReportedCount);
        Assert.False(rec.AllApplied);
        var r2 = rec.Ops.Single(o => o.RuleId == "R2");
        Assert.False(r2.Reported);
        Assert.Null(r2.Outcome);
    }

    [Fact]
    public void Counts_failures()
    {
        var req = Request("R1", "R2", "R3");
        var result = new ElevatedBatchResult(new[]
        {
            Res("R1", ChangeOutcome.Applied),
            Res("R2", ChangeOutcome.PermissionDenied),
            Res("R3", ChangeOutcome.Failed)
        });

        var rec = ElevatedResultReconciler.Reconcile(req, result);

        Assert.Equal(1, rec.AppliedCount);
        Assert.Equal(2, rec.FailedCount);
        Assert.False(rec.AllApplied);
    }

    [Fact]
    public void Reports_unexpected_rule_ids()
    {
        var req = Request("R1");
        var result = new ElevatedBatchResult(new[]
        {
            Res("R1", ChangeOutcome.Applied),
            Res("RX", ChangeOutcome.Applied)
        });

        var rec = ElevatedResultReconciler.Reconcile(req, result);

        Assert.Equal(new[] { "RX" }, rec.UnexpectedRuleIds);
    }

    [Fact]
    public void Detects_schema_mismatch()
    {
        var req = Request("R1");
        var result = new ElevatedBatchResult(new[] { Res("R1", ChangeOutcome.Applied) })
        {
            Schema = "autre/9"
        };

        var rec = ElevatedResultReconciler.Reconcile(req, result);

        Assert.True(rec.SchemaMismatch);
    }

    [Fact]
    public void ToChangeResults_turns_unreported_into_an_explicit_failure()
    {
        var req = Request("R1", "R2");
        var result = new ElevatedBatchResult(new[] { Res("R1", ChangeOutcome.Applied) });

        var changeResults = ElevatedResultReconciler.Reconcile(req, result).ToChangeResults();

        Assert.Equal(2, changeResults.Count);
        Assert.Equal(ChangeOutcome.Applied, changeResults.Single(c => c.RuleId == "R1").Outcome);
        Assert.Equal(ChangeOutcome.Failed, changeResults.Single(c => c.RuleId == "R2").Outcome);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        var req = Request("R1");
        var result = new ElevatedBatchResult(Array.Empty<ElevatedChangeResult>());
        Assert.Throws<ArgumentNullException>(() => ElevatedResultReconciler.Reconcile(null!, result));
        Assert.Throws<ArgumentNullException>(() => ElevatedResultReconciler.Reconcile(req, null!));
    }
}
