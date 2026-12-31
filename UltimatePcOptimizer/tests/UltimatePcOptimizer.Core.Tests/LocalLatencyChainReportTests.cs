using System.Linq;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class LocalLatencyChainReportTests
{
    [Fact]
    public void All_links_at_best_is_tight_with_no_actions()
    {
        var s = LocalLatencyChainReport.Compose(
            InputReadiness.Ready, DpcLatencyVerdict.Good, RefreshAdequacy.Good);
        Assert.Equal(LocalLatencyVerdict.Tight, s.Verdict);
        Assert.Empty(s.Actions);
        Assert.Equal(string.Empty, s.WeakestLink);
    }

    [Fact]
    public void Verdict_follows_the_worst_known_link()
    {
        // DPC problématique (rang 3) domine une entrée prête et un écran bon.
        var s = LocalLatencyChainReport.Compose(
            InputReadiness.Ready, DpcLatencyVerdict.Problematic, RefreshAdequacy.Good);
        Assert.Equal(LocalLatencyVerdict.NeedsAttention, s.Verdict);
        Assert.Contains("latence système (DPC)", s.WeakestLink);
    }

    [Fact]
    public void Minor_single_issue_is_workable()
    {
        var s = LocalLatencyChainReport.Compose(
            InputReadiness.MinorTweaks, DpcLatencyVerdict.Good, RefreshAdequacy.Good);
        Assert.Equal(LocalLatencyVerdict.Workable, s.Verdict);
        Assert.Equal("périphérique d'entrée", s.WeakestLink);
    }

    [Fact]
    public void Actions_are_ordered_by_severity_descending()
    {
        // entrée: NeedsAttention (2), dpc: Problematic (3), écran: Low (2)
        var s = LocalLatencyChainReport.Compose(
            InputReadiness.NeedsAttention, DpcLatencyVerdict.Problematic, RefreshAdequacy.Low);
        Assert.Equal(3, s.Actions.Count);
        // Le DPC (rang 3) vient en premier.
        Assert.Contains("DPC", s.Actions[0]);
    }

    [Fact]
    public void Unknown_measured_links_are_flagged_as_partial_not_assumed_good()
    {
        var s = LocalLatencyChainReport.Compose(
            InputReadiness.Ready, DpcLatencyVerdict.Unknown, RefreshAdequacy.Unknown);
        Assert.Contains("lecture partielle", s.Summary);
        Assert.Contains("latence système (DPC)", s.Summary);
        Assert.Contains("fréquence d'écran", s.Summary);
        // L'entrée est connue et prête → le verdict reste Tight sur les maillons connus.
        Assert.Equal(LocalLatencyVerdict.Tight, s.Verdict);
    }

    [Fact]
    public void Multiple_links_can_share_the_weakest_slot()
    {
        // entrée NeedsAttention (2) et écran Low (2) partagent le pire rang.
        var s = LocalLatencyChainReport.Compose(
            InputReadiness.NeedsAttention, DpcLatencyVerdict.Good, RefreshAdequacy.Low);
        Assert.Contains("périphérique d'entrée", s.WeakestLink);
        Assert.Contains("fréquence d'écran", s.WeakestLink);
    }

    [Fact]
    public void Summary_states_the_local_scope_and_separates_network()
    {
        var s = LocalLatencyChainReport.Compose(
            InputReadiness.Ready, DpcLatencyVerdict.Good, RefreshAdequacy.Good);
        Assert.Contains("LOCALE", s.Summary);
        Assert.Contains("RÉSEAU", s.Summary);
    }

    [Fact]
    public void Never_promises_fps()
    {
        foreach (var input in new[] { InputReadiness.Ready, InputReadiness.NeedsAttention })
            foreach (var dpc in new[] { DpcLatencyVerdict.Good, DpcLatencyVerdict.Problematic, DpcLatencyVerdict.Unknown })
                foreach (var disp in new[] { RefreshAdequacy.Good, RefreshAdequacy.Low, RefreshAdequacy.Unknown })
                {
                    var s = LocalLatencyChainReport.Compose(input, dpc, disp);
                    Assert.False(FpsClaimDetector.ContainsClaim(s.Summary), s.Summary);
                    foreach (var a in s.Actions)
                        Assert.False(FpsClaimDetector.ContainsClaim(a), a);
                }
    }
}
