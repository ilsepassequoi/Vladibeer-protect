using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class VisualClarityEffectsAdvisorTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void None_enabled_is_clear_no_change(int count)
    {
        var a = VisualClarityEffectsAdvisor.Advise(count, UsageScenario.Competitive);
        Assert.Equal(VisualClarityVerdict.NoneEnabledClear, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    public void Enabled_in_competitive_suggests_turning_off(int count)
    {
        var a = VisualClarityEffectsAdvisor.Advise(count, UsageScenario.Competitive);
        Assert.Equal(VisualClarityVerdict.EnabledCompetitiveConsiderOff, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Streaming)]
    [InlineData(UsageScenario.Mixed)]
    public void Enabled_outside_competitive_is_a_preference_no_change(UsageScenario scenario)
    {
        var a = VisualClarityEffectsAdvisor.Advise(2, scenario);
        Assert.Equal(VisualClarityVerdict.EnabledPreferenceModestGain, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Singular_and_plural_wording_match_the_count()
    {
        Assert.Contains("Un effet cosmétique est activé", VisualClarityEffectsAdvisor.Advise(1, UsageScenario.General).Advice);
        Assert.Contains("Plusieurs effets cosmétiques sont activés", VisualClarityEffectsAdvisor.Advise(3, UsageScenario.General).Advice);
    }

    [Fact]
    public void Scenario_is_echoed_back()
    {
        var a = VisualClarityEffectsAdvisor.Advise(0, UsageScenario.Streaming);
        Assert.Equal(UsageScenario.Streaming, a.Scenario);
    }

    [Fact]
    public void Never_promises_fps_across_a_sweep()
    {
        foreach (var count in new[] { -1, 0, 1, 2, 3, 4 })
            foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive,
                         UsageScenario.Streaming, UsageScenario.Mixed })
            {
                var advice = VisualClarityEffectsAdvisor.Advise(count, scenario).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
