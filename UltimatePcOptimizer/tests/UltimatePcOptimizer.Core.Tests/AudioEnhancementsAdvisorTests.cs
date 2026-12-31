using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class AudioEnhancementsAdvisorTests
{
    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Streaming)]
    [InlineData(UsageScenario.Mixed)]
    public void Disabled_is_unprocessed_no_change(UsageScenario scenario)
    {
        var a = AudioEnhancementsAdvisor.Advise(enhancementsEnabled: false, scenario);
        Assert.Equal(AudioEnhancementsVerdict.DisabledUnprocessed, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Enabled_in_competitive_suggests_turning_off()
    {
        var a = AudioEnhancementsAdvisor.Advise(enhancementsEnabled: true, UsageScenario.Competitive);
        Assert.Equal(AudioEnhancementsVerdict.EnabledCompetitiveConsiderOff, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("directionnels", a.Advice);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Streaming)]
    [InlineData(UsageScenario.Mixed)]
    public void Enabled_outside_competitive_is_optional_preference(UsageScenario scenario)
    {
        var a = AudioEnhancementsAdvisor.Advise(enhancementsEnabled: true, scenario);
        Assert.Equal(AudioEnhancementsVerdict.EnabledOptionalPreference, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("goût", a.Advice);
    }

    [Fact]
    public void Scenario_is_echoed_back()
    {
        var a = AudioEnhancementsAdvisor.Advise(true, UsageScenario.Streaming);
        Assert.Equal(UsageScenario.Streaming, a.Scenario);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var enabled in new[] { true, false })
            foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive,
                         UsageScenario.Streaming, UsageScenario.Mixed })
            {
                var advice = AudioEnhancementsAdvisor.Advise(enabled, scenario).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
