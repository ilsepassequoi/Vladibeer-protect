using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MmcssProfileReportTests
{
    private static MmcssResponsivenessAdvice Resp(int value) => MmcssResponsivenessAdvisor.Advise(value);
    private static NetworkThrottlingIndexAdvice Net(long value) => NetworkThrottlingIndexAdvisor.Advise(value);

    [Fact]
    public void Both_default_is_clean()
    {
        var r = MmcssProfileReport.Evaluate(Resp(20), Net(10));
        Assert.Equal(MmcssProfileReadiness.Clean, r.Readiness);
        Assert.Contains("Rien à faire", r.PrimaryStep);
    }

    [Fact]
    public void Only_a_harmless_network_placebo_is_minor()
    {
        var net = Net(0xFFFFFFFFL); // DisabledPlacebo
        var r = MmcssProfileReport.Evaluate(Resp(20), net);
        Assert.Equal(MmcssProfileReadiness.MinorTweaksPresent, r.Readiness);
        // Le seul axe non-défaut est le réseau → l'étape reprend son conseil verbatim.
        Assert.Equal(net.Advice, r.PrimaryStep);
    }

    [Fact]
    public void A_risky_responsiveness_value_forces_needs_attention()
    {
        var resp = Resp(0); // SetToZeroRisky
        var r = MmcssProfileReport.Evaluate(resp, Net(10));
        Assert.Equal(MmcssProfileReadiness.NeedsAttention, r.Readiness);
        Assert.Equal(resp.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Network_rank2_outranks_responsiveness_rank1()
    {
        var resp = Resp(10);          // LoweredModestly (rank 1)
        var net = Net(5);             // LoweredBelowDefault (rank 2)
        var r = MmcssProfileReport.Evaluate(resp, net);
        Assert.Equal(MmcssProfileReadiness.NeedsAttention, r.Readiness);
        Assert.Equal(net.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Ties_at_rank2_go_to_responsiveness()
    {
        var resp = Resp(0);           // SetToZeroRisky (rank 2)
        var net = Net(5);             // LoweredBelowDefault (rank 2)
        var r = MmcssProfileReport.Evaluate(resp, net);
        Assert.Equal(MmcssProfileReadiness.NeedsAttention, r.Readiness);
        Assert.Equal(resp.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<ArgumentNullException>(() => MmcssProfileReport.Evaluate(null!, Net(10)));
        Assert.Throws<ArgumentNullException>(() => MmcssProfileReport.Evaluate(Resp(20), null!));
    }

    [Fact]
    public void Summary_reflects_both_sub_verdicts()
    {
        var r = MmcssProfileReport.Evaluate(Resp(20), Net(10));
        Assert.Contains("SystemResponsiveness", r.Summary);
        Assert.Contains("NetworkThrottlingIndex", r.Summary);
    }

    [Fact]
    public void Never_promises_fps_across_combinations()
    {
        int[] respValues = { 20, 10, 0, 200 };
        long[] netValues = { 10L, 0xFFFFFFFFL, 70L, 5L, -1L };
        foreach (var rv in respValues)
            foreach (var nv in netValues)
            {
                var r = MmcssProfileReport.Evaluate(Resp(rv), Net(nv));
                Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep), $"Étape ({rv},{nv}) : « {r.PrimaryStep} »");
                Assert.False(FpsClaimDetector.ContainsClaim(r.Summary), $"Résumé ({rv},{nv}) : « {r.Summary} »");
            }
    }
}
