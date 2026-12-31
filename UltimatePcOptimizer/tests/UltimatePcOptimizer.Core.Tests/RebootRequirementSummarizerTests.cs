using System;
using System.Collections.Generic;
using UltimatePcOptimizer.Core.Abstractions;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class RebootRequirementSummarizerTests
{
    private static ChangeResult Res(string ruleId, ChangeOutcome outcome) =>
        new(ruleId, outcome, "msg", null);

    private static Dictionary<string, bool> Map(params (string, bool)[] kv)
    {
        var d = new Dictionary<string, bool>(StringComparer.Ordinal);
        foreach (var (k, v) in kv) d[k] = v;
        return d;
    }

    private static RebootRequirementSummary Sum(
        IReadOnlyList<ChangeResult> results, IReadOnlyDictionary<string, bool> map) =>
        RebootRequirementSummarizer.Summarize(results, map);

    [Fact]
    public void Applied_needing_reboot_is_pending_not_active()
    {
        var s = Sum(new[] { Res("HAGS", ChangeOutcome.Applied) }, Map(("HAGS", true)));
        Assert.Equal(RebootEffectState.PendingReboot, s.Items[0].State);
        Assert.Equal(1, s.PendingRebootCount);
        Assert.True(s.RebootRecommended);
    }

    [Fact]
    public void Applied_without_reboot_is_effective_now()
    {
        var s = Sum(new[] { Res("GameDvr", ChangeOutcome.Applied) }, Map(("GameDvr", false)));
        Assert.Equal(RebootEffectState.EffectiveNow, s.Items[0].State);
        Assert.Equal(1, s.EffectiveNowCount);
        Assert.False(s.RebootRecommended);
    }

    [Fact]
    public void Already_at_desired_value_needs_no_reboot_even_if_rule_would()
    {
        // Rien n'a changé : aucun redémarrage à attendre.
        var s = Sum(new[] { Res("HAGS", ChangeOutcome.AlreadyAtDesiredValue) }, Map(("HAGS", true)));
        Assert.Equal(RebootEffectState.EffectiveNow, s.Items[0].State);
        Assert.Equal(0, s.PendingRebootCount);
    }

    [Theory]
    [InlineData(ChangeOutcome.Failed)]
    [InlineData(ChangeOutcome.PermissionDenied)]
    [InlineData(ChangeOutcome.SkippedPreconditionFailed)]
    [InlineData(ChangeOutcome.NotSupported)]
    public void Not_applied_outcomes_await_no_reboot(ChangeOutcome outcome)
    {
        var s = Sum(new[] { Res("HAGS", outcome) }, Map(("HAGS", true)));
        Assert.Equal(RebootEffectState.NotApplied, s.Items[0].State);
        Assert.Equal(1, s.NotAppliedCount);
        Assert.False(s.RebootRecommended);
    }

    [Fact]
    public void Applied_rule_absent_from_map_is_undetermined()
    {
        var s = Sum(new[] { Res("Mystery", ChangeOutcome.Applied) }, Map());
        Assert.Equal(RebootEffectState.RebootUnknown, s.Items[0].State);
        Assert.Equal(1, s.RebootUnknownCount);
        Assert.True(s.HasUndetermined);
        Assert.False(s.RebootRecommended); // undetermined n'est pas une recommandation
    }

    [Fact]
    public void Counts_sum_to_item_count_over_a_mixed_batch()
    {
        var s = Sum(new[]
        {
            Res("HAGS", ChangeOutcome.Applied),              // pending
            Res("GameDvr", ChangeOutcome.Applied),           // effective
            Res("VisualFx", ChangeOutcome.AlreadyAtDesiredValue), // effective
            Res("Svc", ChangeOutcome.Failed),                // not applied
            Res("Mystery", ChangeOutcome.Applied),           // unknown
        }, Map(("HAGS", true), ("GameDvr", false), ("VisualFx", false), ("Svc", true)));

        Assert.Equal(5, s.Items.Count);
        Assert.Equal(s.Items.Count,
            s.EffectiveNowCount + s.PendingRebootCount + s.NotAppliedCount + s.RebootUnknownCount);
        Assert.Equal(1, s.PendingRebootCount);
        Assert.Equal(2, s.EffectiveNowCount);
        Assert.Equal(1, s.NotAppliedCount);
        Assert.Equal(1, s.RebootUnknownCount);
        Assert.True(s.RebootRecommended);
        Assert.True(s.HasUndetermined);
    }

    [Fact]
    public void Empty_results_recommend_nothing()
    {
        var s = Sum(Array.Empty<ChangeResult>(), Map());
        Assert.Empty(s.Items);
        Assert.False(s.RebootRecommended);
        Assert.False(s.HasUndetermined);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<ArgumentNullException>(() => RebootRequirementSummarizer.Summarize(null!, Map()));
        Assert.Throws<ArgumentNullException>(
            () => RebootRequirementSummarizer.Summarize(Array.Empty<ChangeResult>(), null!));
    }
}
