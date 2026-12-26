using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MonitorInputLagModeAdvisorTests
{
    [Fact]
    public void Not_available_means_nothing_to_toggle()
    {
        var a = MonitorInputLagModeAdvisor.Advise(modeAvailable: false, modeEnabled: false, UsageScenario.Competitive);
        Assert.Equal(MonitorInputLagModeVerdict.NotAvailable, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Available_but_disabled_recommends_enabling()
    {
        var a = MonitorInputLagModeAdvisor.Advise(modeAvailable: true, modeEnabled: false, UsageScenario.General);
        Assert.Equal(MonitorInputLagModeVerdict.AvailableEnableRecommended, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("latence d'affichage", a.Advice);
    }

    [Fact]
    public void Already_enabled_is_good_no_change()
    {
        var a = MonitorInputLagModeAdvisor.Advise(modeAvailable: true, modeEnabled: true, UsageScenario.General);
        Assert.Equal(MonitorInputLagModeVerdict.EnabledGood, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Competitive_adds_a_note_when_suggesting_enable()
    {
        var general = MonitorInputLagModeAdvisor.Advise(true, false, UsageScenario.General);
        var competitive = MonitorInputLagModeAdvisor.Advise(true, false, UsageScenario.Competitive);
        Assert.DoesNotContain("En compétition", general.Advice);
        Assert.Contains("En compétition", competitive.Advice);
    }

    [Fact]
    public void Scenario_is_echoed_back()
    {
        var a = MonitorInputLagModeAdvisor.Advise(true, true, UsageScenario.Streaming);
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
                    var advice = MonitorInputLagModeAdvisor.Advise(available, enabled, scenario).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
