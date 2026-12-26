using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class QosDscpAdvisorTests
{
    [Fact]
    public void Not_configured_no_congestion_is_nothing_to_do()
    {
        var a = QosDscpAdvisor.Advise(pcQosPolicyConfigured: false, routerHonorsDscp: false, upstreamCongested: false);
        Assert.Equal(QosDscpVerdict.NotConfiguredFineNoCongestion, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Not_configured_but_congested_points_to_router()
    {
        var a = QosDscpAdvisor.Advise(false, routerHonorsDscp: false, upstreamCongested: true);
        Assert.Equal(QosDscpVerdict.NotConfiguredCongestedUseRouter, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("SQM", a.Advice);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Configured_but_router_ignores_is_placebo(bool congested)
    {
        var a = QosDscpAdvisor.Advise(pcQosPolicyConfigured: true, routerHonorsDscp: false, upstreamCongested: congested);
        Assert.Equal(QosDscpVerdict.ConfiguredButRouterIgnoresPlacebo, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Configured_honored_with_congestion_is_effective()
    {
        var a = QosDscpAdvisor.Advise(true, routerHonorsDscp: true, upstreamCongested: true);
        Assert.Equal(QosDscpVerdict.ConfiguredEffective, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Configured_honored_without_congestion_has_no_effect_now()
    {
        var a = QosDscpAdvisor.Advise(true, routerHonorsDscp: true, upstreamCongested: false);
        Assert.Equal(QosDscpVerdict.ConfiguredHonoredButNoCongestion, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var configured in new[] { true, false })
            foreach (var honors in new[] { true, false })
                foreach (var congested in new[] { true, false })
                {
                    var advice = QosDscpAdvisor.Advise(configured, honors, congested).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
