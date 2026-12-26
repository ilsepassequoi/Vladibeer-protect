using System;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class TearFreeReadinessReportTests
{
    private static AdaptiveSyncAdvice Vrr(bool supported, bool enabled) =>
        AdaptiveSyncAdvisor.Advise(supported, enabled, UsageScenario.Competitive);

    private static VSyncAdvice VSync(bool vrrActive, bool driverVsync, bool capped) =>
        VSyncAdvisor.Advise(vrrActive, driverVsync, capped, UsageScenario.Competitive);

    [Fact]
    public void Vrr_active_with_optimal_vsync_is_ready()
    {
        var r = TearFreeReadinessReport.Evaluate(Vrr(true, true), VSync(true, true, true));
        Assert.Equal(TearFreeReadiness.Ready, r.Readiness);
        Assert.Contains("prêt", r.Summary);
    }

    [Fact]
    public void Vrr_supported_but_disabled_prioritizes_enabling_vrr()
    {
        var adaptive = Vrr(true, false);
        var r = TearFreeReadinessReport.Evaluate(adaptive, VSync(false, false, false));
        Assert.Equal(TearFreeReadiness.ActionWouldImprove, r.Readiness);
        // L'étape fondatrice reprend mot pour mot le conseil synchro adaptative.
        Assert.Equal(adaptive.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Vrr_active_but_config_incomplete_reuses_vsync_step()
    {
        var sync = VSync(true, false, false); // VRR active, plafond + vsync pilote manquants
        var r = TearFreeReadinessReport.Evaluate(Vrr(true, true), sync);
        Assert.Equal(TearFreeReadiness.ActionWouldImprove, r.Readiness);
        Assert.Equal(sync.Advice, r.PrimaryStep);
    }

    [Fact]
    public void No_vrr_hardware_is_a_hardware_limited_tradeoff()
    {
        var sync = VSync(false, true, false);
        var r = TearFreeReadinessReport.Evaluate(Vrr(false, false), sync);
        Assert.Equal(TearFreeReadiness.HardwareLimitedTradeoff, r.Readiness);
        Assert.Equal(sync.Advice, r.PrimaryStep);
        Assert.Contains("matériel", r.Summary);
    }

    [Fact]
    public void Evaluate_rejects_null_sub_advices()
    {
        Assert.Throws<ArgumentNullException>(() =>
            TearFreeReadinessReport.Evaluate(null!, VSync(true, true, true)));
        Assert.Throws<ArgumentNullException>(() =>
            TearFreeReadinessReport.Evaluate(Vrr(true, true), null!));
    }

    [Fact]
    public void Summary_reflects_both_sub_verdicts()
    {
        var r = TearFreeReadinessReport.Evaluate(Vrr(true, false), VSync(false, false, false));
        Assert.Contains("Synchro adaptative : à activer", r.Summary);
        Assert.Contains("V-Sync :", r.Summary);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var supported in new[] { true, false })
            foreach (var enabled in new[] { true, false })
                foreach (var vrrActive in new[] { true, false })
                    foreach (var driverVsync in new[] { true, false })
                        foreach (var capped in new[] { true, false })
                        {
                            var r = TearFreeReadinessReport.Evaluate(
                                Vrr(supported, enabled), VSync(vrrActive, driverVsync, capped));
                            Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep),
                                $"Promesse de FPS (étape) : « {r.PrimaryStep} »");
                            Assert.False(FpsClaimDetector.ContainsClaim(r.Summary),
                                $"Promesse de FPS (résumé) : « {r.Summary} »");
                        }
    }
}
