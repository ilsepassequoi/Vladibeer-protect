using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MicNoiseSuppressionAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Off_has_no_cost_no_change(bool tight)
    {
        var a = MicNoiseSuppressionAdvisor.Advise(NoiseSuppressionMethod.Off, tight, UsageScenario.Streaming);
        Assert.Equal(NoiseSuppressionVerdict.OffNoCost, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Light_is_a_good_balance_no_change(bool tight)
    {
        var a = MicNoiseSuppressionAdvisor.Advise(NoiseSuppressionMethod.Light, tight, UsageScenario.Streaming);
        Assert.Equal(NoiseSuppressionVerdict.LightGoodBalance, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Heavy_with_tight_resources_suggests_lighter()
    {
        var a = MicNoiseSuppressionAdvisor.Advise(NoiseSuppressionMethod.Heavy, resourcesTight: true, UsageScenario.Streaming);
        Assert.Equal(NoiseSuppressionVerdict.HeavyCostlyConsiderLighter, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Heavy_with_headroom_is_cleanest_no_change()
    {
        var a = MicNoiseSuppressionAdvisor.Advise(NoiseSuppressionMethod.Heavy, resourcesTight: false, UsageScenario.Streaming);
        Assert.Equal(NoiseSuppressionVerdict.HeavyCleanWithHeadroom, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Audience_note_differs_between_streaming_and_solo()
    {
        var streaming = MicNoiseSuppressionAdvisor.Advise(NoiseSuppressionMethod.Light, false, UsageScenario.Streaming);
        var solo = MicNoiseSuppressionAdvisor.Advise(NoiseSuppressionMethod.Light, false, UsageScenario.General);
        Assert.Contains("spectateurs", streaming.Advice);
        Assert.Contains("coéquipiers", solo.Advice);
    }

    [Fact]
    public void Scenario_is_echoed_back()
    {
        var a = MicNoiseSuppressionAdvisor.Advise(NoiseSuppressionMethod.Off, false, UsageScenario.Mixed);
        Assert.Equal(UsageScenario.Mixed, a.Scenario);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var method in new[] { NoiseSuppressionMethod.Off, NoiseSuppressionMethod.Light, NoiseSuppressionMethod.Heavy })
            foreach (var tight in new[] { true, false })
                foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive,
                             UsageScenario.Streaming, UsageScenario.Mixed })
                {
                    var advice = MicNoiseSuppressionAdvisor.Advise(method, tight, scenario).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
