using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class VSyncAdvisorTests
{
    [Fact]
    public void Vrr_with_cap_and_driver_vsync_is_optimal()
    {
        var a = VSyncAdvisor.Advise(vrrActive: true, driverVsyncEnabled: true,
            frameRateCappedBelowRefresh: true, UsageScenario.Competitive);
        Assert.Equal(VSyncVerdict.VrrOptimalCapPlusVsync, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(false, true)]   // cap manquant
    [InlineData(true, false)]   // vsync pilote manquante
    [InlineData(false, false)]  // les deux manquent
    public void Vrr_incomplete_suggests_completing_the_config(bool vsync, bool capped)
    {
        var a = VSyncAdvisor.Advise(vrrActive: true, driverVsyncEnabled: vsync,
            frameRateCappedBelowRefresh: capped, UsageScenario.Competitive);
        Assert.Equal(VSyncVerdict.VrrAddCapAndVsyncBackstop, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("garde-fou", a.Advice);
    }

    [Fact]
    public void No_vrr_vsync_off_is_a_tearing_tradeoff()
    {
        var a = VSyncAdvisor.Advise(vrrActive: false, driverVsyncEnabled: false,
            frameRateCappedBelowRefresh: false, UsageScenario.Competitive);
        Assert.Equal(VSyncVerdict.NoVrrVsyncOffTearingTradeoff, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("déchirure", a.Advice);
    }

    [Fact]
    public void No_vrr_vsync_on_is_a_latency_tradeoff()
    {
        var a = VSyncAdvisor.Advise(vrrActive: false, driverVsyncEnabled: true,
            frameRateCappedBelowRefresh: false, UsageScenario.General);
        Assert.Equal(VSyncVerdict.NoVrrVsyncOnLatencyTradeoff, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("latence", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_states_and_scenarios()
    {
        foreach (var vrr in new[] { true, false })
            foreach (var vsync in new[] { true, false })
                foreach (var capped in new[] { true, false })
                    foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive,
                                 UsageScenario.Streaming, UsageScenario.Mixed })
                    {
                        var advice = VSyncAdvisor.Advise(vrr, vsync, capped, scenario).Advice;
                        Assert.False(string.IsNullOrWhiteSpace(advice));
                        Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                    }
    }
}
