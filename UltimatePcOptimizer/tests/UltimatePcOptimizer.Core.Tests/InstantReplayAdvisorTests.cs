using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class InstantReplayAdvisorTests
{
    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Competitive)]
    public void Disabled_has_no_overhead_no_change(UsageScenario scenario)
    {
        var a = InstantReplayAdvisor.Advise(instantReplayEnabled: false, usesClips: false, scenario);
        Assert.Equal(InstantReplayVerdict.DisabledNoOverhead, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Competitive)]
    public void Enabled_and_used_is_reasonable_no_change(UsageScenario scenario)
    {
        var a = InstantReplayAdvisor.Advise(instantReplayEnabled: true, usesClips: true, scenario);
        Assert.Equal(InstantReplayVerdict.EnabledAndUsedReasonable, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Mixed)]
    public void Enabled_unused_in_competitive_suggests_turning_off(UsageScenario scenario)
    {
        var a = InstantReplayAdvisor.Advise(instantReplayEnabled: true, usesClips: false, scenario);
        Assert.Equal(InstantReplayVerdict.EnabledUnusedCompetitiveConsiderOff, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Streaming)]
    public void Enabled_unused_outside_competitive_is_optional(UsageScenario scenario)
    {
        var a = InstantReplayAdvisor.Advise(instantReplayEnabled: true, usesClips: false, scenario);
        Assert.Equal(InstantReplayVerdict.EnabledUnusedOptionalOff, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Scenario_is_echoed_back()
    {
        var a = InstantReplayAdvisor.Advise(true, true, UsageScenario.Streaming);
        Assert.Equal(UsageScenario.Streaming, a.Scenario);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var enabled in new[] { true, false })
            foreach (var used in new[] { true, false })
                foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive,
                             UsageScenario.Streaming, UsageScenario.Mixed })
                {
                    var advice = InstantReplayAdvisor.Advise(enabled, used, scenario).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
