using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class WindowedGameOptimizationsAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Not_available_points_back_to_exclusive_fullscreen(bool enabledIgnored)
    {
        var a = WindowedGameOptimizationsAdvisor.Advise(
            featureAvailable: false, featureEnabled: enabledIgnored, UsageScenario.Competitive);
        Assert.Equal(WindowedGameOptimizationsVerdict.NotAvailableOlderWindows, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("plein écran exclusif", a.Advice);
    }

    [Fact]
    public void Available_but_disabled_is_recommended_to_enable()
    {
        var a = WindowedGameOptimizationsAdvisor.Advise(
            featureAvailable: true, featureEnabled: false, UsageScenario.Mixed);
        Assert.Equal(WindowedGameOptimizationsVerdict.AvailableEnableRecommended, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("modèle de retournement", a.Advice);
    }

    [Fact]
    public void Already_enabled_needs_no_change()
    {
        var a = WindowedGameOptimizationsAdvisor.Advise(
            featureAvailable: true, featureEnabled: true, UsageScenario.General);
        Assert.Equal(WindowedGameOptimizationsVerdict.AlreadyEnabled, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Competitive_when_enabled_mentions_marginal_exclusive_edge()
    {
        var comp = WindowedGameOptimizationsAdvisor.Advise(true, true, UsageScenario.Competitive).Advice;
        var general = WindowedGameOptimizationsAdvisor.Advise(true, true, UsageScenario.General).Advice;
        Assert.Contains("marginal", comp);
        Assert.DoesNotContain("marginal", general);
    }

    [Fact]
    public void Never_promises_fps_across_all_states_and_scenarios()
    {
        foreach (var available in new[] { true, false })
            foreach (var enabled in new[] { true, false })
                foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive,
                             UsageScenario.Streaming, UsageScenario.Mixed })
                {
                    var advice = WindowedGameOptimizationsAdvisor.Advise(available, enabled, scenario).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
