using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class RawInputAdvisorTests
{
    [Fact]
    public void Not_available_defers_to_windows()
    {
        var a = RawInputAdvisor.Advise(rawInputAvailable: false, rawInputEnabled: false, UsageScenario.Competitive);
        Assert.Equal(RawInputVerdict.NotAvailableDeferToWindows, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Competitive)]
    public void Enabled_is_consistent_no_change(UsageScenario scenario)
    {
        var a = RawInputAdvisor.Advise(true, rawInputEnabled: true, scenario);
        Assert.Equal(RawInputVerdict.EnabledConsistent, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Mixed)]
    public void Disabled_in_competitive_or_mixed_suggests_enabling(UsageScenario scenario)
    {
        var a = RawInputAdvisor.Advise(true, rawInputEnabled: false, scenario);
        Assert.Equal(RawInputVerdict.DisabledCompetitiveEnable, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Streaming)]
    public void Disabled_in_casual_is_optional(UsageScenario scenario)
    {
        var a = RawInputAdvisor.Advise(true, rawInputEnabled: false, scenario);
        Assert.Equal(RawInputVerdict.DisabledCasualOptional, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Scenario_is_echoed_back()
    {
        var a = RawInputAdvisor.Advise(false, false, UsageScenario.Streaming);
        Assert.Equal(UsageScenario.Streaming, a.Scenario);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var available in new[] { true, false })
            foreach (var enabled in new[] { true, false })
                foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive,
                             UsageScenario.Streaming, UsageScenario.Mixed })
                {
                    var advice = RawInputAdvisor.Advise(available, enabled, scenario).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
