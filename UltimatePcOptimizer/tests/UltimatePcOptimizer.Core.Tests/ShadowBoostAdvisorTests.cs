using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ShadowBoostAdvisorTests
{
    [Fact]
    public void Active_in_competitive_is_reasonable_no_change()
    {
        var a = ShadowBoostAdvisor.Advise(shadowBoostActive: true, UsageScenario.Competitive);
        Assert.Equal(ShadowBoostVerdict.ActiveCompetitiveReasonable, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Inactive_in_competitive_is_optional_to_try()
    {
        var a = ShadowBoostAdvisor.Advise(shadowBoostActive: false, UsageScenario.Competitive);
        Assert.Equal(ShadowBoostVerdict.InactiveCompetitiveOptional, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("ESSAYER", a.Advice);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Streaming)]
    [InlineData(UsageScenario.Mixed)]
    public void Active_outside_competitive_suggests_returning_to_neutral(UsageScenario scenario)
    {
        var a = ShadowBoostAdvisor.Advise(shadowBoostActive: true, scenario);
        Assert.Equal(ShadowBoostVerdict.ActiveNonCompetitiveConsiderNeutral, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("neutre", a.Advice);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Streaming)]
    [InlineData(UsageScenario.Mixed)]
    public void Neutral_outside_competitive_is_appropriate_no_change(UsageScenario scenario)
    {
        var a = ShadowBoostAdvisor.Advise(shadowBoostActive: false, scenario);
        Assert.Equal(ShadowBoostVerdict.NeutralAppropriate, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Scenario_is_echoed_back()
    {
        var a = ShadowBoostAdvisor.Advise(true, UsageScenario.Streaming);
        Assert.Equal(UsageScenario.Streaming, a.Scenario);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var active in new[] { true, false })
            foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive,
                         UsageScenario.Streaming, UsageScenario.Mixed })
            {
                var advice = ShadowBoostAdvisor.Advise(active, scenario).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
