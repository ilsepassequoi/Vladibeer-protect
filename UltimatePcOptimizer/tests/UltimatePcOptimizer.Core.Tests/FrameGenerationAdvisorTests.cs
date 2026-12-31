using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class FrameGenerationAdvisorTests
{
    [Fact]
    public void Not_supported_has_nothing_to_enable()
    {
        var a = FrameGenerationAdvisor.Advise(false, true, false, UsageScenario.General);
        Assert.Equal(FrameGenerationVerdict.NotSupportedByGame, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Competitive_enabled_suggests_disabling()
    {
        var a = FrameGenerationAdvisor.Advise(true, true, frameGenEnabled: true, UsageScenario.Competitive);
        Assert.Equal(FrameGenerationVerdict.CompetitiveAvoidLatency, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("Désactivez-la", a.Advice);
    }

    [Fact]
    public void Competitive_off_is_fine_no_change()
    {
        var a = FrameGenerationAdvisor.Advise(true, true, frameGenEnabled: false, UsageScenario.Competitive);
        Assert.Equal(FrameGenerationVerdict.CompetitiveAvoidLatency, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Low_base_rate_is_not_recommended(bool enabled)
    {
        var a = FrameGenerationAdvisor.Advise(true, adequateBaseFrameRate: false, enabled, UsageScenario.General);
        Assert.Equal(FrameGenerationVerdict.LowBaseFrameRateNotRecommended, a.Verdict);
        Assert.Equal(enabled, a.ChangeSuggested); // suggère de désactiver seulement si actuellement activée
        Assert.Contains("base", a.Advice);
    }

    [Fact]
    public void Enabled_non_competitive_with_good_base_is_a_smoothness_tradeoff()
    {
        var a = FrameGenerationAdvisor.Advise(true, true, true, UsageScenario.General);
        Assert.Equal(FrameGenerationVerdict.EnabledSmoothnessTradeoff, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("latence", a.Advice);
    }

    [Fact]
    public void Off_non_competitive_with_good_base_is_optional()
    {
        var a = FrameGenerationAdvisor.Advise(true, true, false, UsageScenario.Streaming);
        Assert.Equal(FrameGenerationVerdict.SupportedOffOptionalForSmoothness, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_states_and_scenarios()
    {
        foreach (var supported in new[] { true, false })
            foreach (var baseOk in new[] { true, false })
                foreach (var enabled in new[] { true, false })
                    foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive,
                                 UsageScenario.Streaming, UsageScenario.Mixed })
                    {
                        var advice = FrameGenerationAdvisor.Advise(supported, baseOk, enabled, scenario).Advice;
                        Assert.False(string.IsNullOrWhiteSpace(advice));
                        Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                    }
    }
}
