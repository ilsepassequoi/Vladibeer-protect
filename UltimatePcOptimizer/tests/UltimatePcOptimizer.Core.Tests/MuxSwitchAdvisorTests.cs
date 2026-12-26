using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MuxSwitchAdvisorTests
{
    [Fact]
    public void No_mux_switch_means_nothing_to_toggle()
    {
        var a = MuxSwitchAdvisor.Advise(hasMuxSwitch: false, MuxMode.Hybrid, onAcPower: true, UsageScenario.Competitive);
        Assert.Equal(MuxSwitchVerdict.NoMuxSwitch, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Discrete_on_ac_is_optimal_no_change()
    {
        var a = MuxSwitchAdvisor.Advise(true, MuxMode.Discrete, onAcPower: true, UsageScenario.General);
        Assert.Equal(MuxSwitchVerdict.DiscreteOnAcOptimal, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Hybrid_on_ac_suggests_discrete()
    {
        var a = MuxSwitchAdvisor.Advise(true, MuxMode.Hybrid, onAcPower: true, UsageScenario.General);
        Assert.Equal(MuxSwitchVerdict.HybridOnAcConsiderDiscrete, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Hybrid_on_ac_adds_competitive_note_only_when_competitive()
    {
        var general = MuxSwitchAdvisor.Advise(true, MuxMode.Hybrid, true, UsageScenario.General);
        var competitive = MuxSwitchAdvisor.Advise(true, MuxMode.Hybrid, true, UsageScenario.Competitive);
        Assert.DoesNotContain("compétition", general.Advice);
        Assert.Contains("compétition", competitive.Advice);
    }

    [Fact]
    public void Hybrid_on_battery_is_kept_no_change()
    {
        var a = MuxSwitchAdvisor.Advise(true, MuxMode.Hybrid, onAcPower: false, UsageScenario.General);
        Assert.Equal(MuxSwitchVerdict.HybridOnBatteryKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Discrete_on_battery_is_reconsidered_no_forced_change()
    {
        var a = MuxSwitchAdvisor.Advise(true, MuxMode.Discrete, onAcPower: false, UsageScenario.Competitive);
        Assert.Equal(MuxSwitchVerdict.DiscreteOnBatteryReconsider, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Scenario_is_echoed_back()
    {
        var a = MuxSwitchAdvisor.Advise(false, MuxMode.Hybrid, true, UsageScenario.Streaming);
        Assert.Equal(UsageScenario.Streaming, a.Scenario);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var hasMux in new[] { true, false })
            foreach (var mode in new[] { MuxMode.Hybrid, MuxMode.Discrete })
                foreach (var ac in new[] { true, false })
                    foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive,
                                 UsageScenario.Streaming, UsageScenario.Mixed })
                    {
                        var advice = MuxSwitchAdvisor.Advise(hasMux, mode, ac, scenario).Advice;
                        Assert.False(string.IsNullOrWhiteSpace(advice));
                        Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                    }
    }
}
