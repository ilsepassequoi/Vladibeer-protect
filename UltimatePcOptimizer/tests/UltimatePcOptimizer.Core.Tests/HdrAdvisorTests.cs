using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class HdrAdvisorTests
{
    private static readonly UsageScenario[] Scenarios =
    {
        UsageScenario.General, UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.Mixed
    };

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Unsupported_display_is_not_supported_whatever_the_toggle(bool enabled)
    {
        var a = HdrAdvisor.Advise(displaySupportsHdr: false, hdrEnabledOnDesktop: enabled, UsageScenario.General);
        Assert.Equal(HdrVerdict.NotSupported, a.Verdict);
        Assert.Contains("pas détecté comme compatible HDR", a.Advice);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Streaming)]
    [InlineData(UsageScenario.Mixed)]
    public void Supported_but_off_is_a_valid_preference(UsageScenario scenario)
    {
        var a = HdrAdvisor.Advise(displaySupportsHdr: true, hdrEnabledOnDesktop: false, scenario);
        Assert.Equal(HdrVerdict.SupportedButOff, a.Verdict);
        Assert.Contains("choix valable", a.Advice);
    }

    [Fact]
    public void Off_in_competitive_mentions_latency_and_constancy()
    {
        var a = HdrAdvisor.Advise(true, false, UsageScenario.Competitive);
        Assert.Contains("rendu constant", a.Advice);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Streaming)]
    [InlineData(UsageScenario.Mixed)]
    public void On_reminds_about_sdr_calibration(UsageScenario scenario)
    {
        var a = HdrAdvisor.Advise(displaySupportsHdr: true, hdrEnabledOnDesktop: true, scenario);
        Assert.Equal(HdrVerdict.OnMindSdrAndLatency, a.Verdict);
        Assert.Contains("Étalonnage", a.Advice);
    }

    [Fact]
    public void On_in_competitive_mentions_checking_display_latency()
    {
        var a = HdrAdvisor.Advise(true, true, UsageScenario.Competitive);
        Assert.Contains("latence d'affichage", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_states()
    {
        foreach (var supports in new[] { true, false })
            foreach (var enabled in new[] { true, false })
                foreach (var s in Scenarios)
                {
                    var advice = HdrAdvisor.Advise(supports, enabled, s).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
