using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class CpuCStatesAdvisorTests
{
    [Fact]
    public void Enabled_without_spikes_is_healthy_default_no_change()
    {
        var a = CpuCStatesAdvisor.Advise(cStatesEnabled: true, latencySpikesObserved: false, UsageScenario.General);
        Assert.Equal(CpuCStatesVerdict.EnabledHealthyDefault, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Enabled_with_spikes_suggests_a_targeted_experiment()
    {
        var a = CpuCStatesAdvisor.Advise(cStatesEnabled: true, latencySpikesObserved: true, UsageScenario.Competitive);
        Assert.Equal(CpuCStatesVerdict.EnabledSpikesConsiderExperiment, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Enabled_with_spikes_adds_competitive_note_only_when_competitive()
    {
        var general = CpuCStatesAdvisor.Advise(true, true, UsageScenario.General);
        var competitive = CpuCStatesAdvisor.Advise(true, true, UsageScenario.Competitive);
        Assert.DoesNotContain("compétitif", general.Advice);
        Assert.Contains("compétitif", competitive.Advice);
    }

    [Fact]
    public void Disabled_without_spikes_suggests_reenabling()
    {
        var a = CpuCStatesAdvisor.Advise(cStatesEnabled: false, latencySpikesObserved: false, UsageScenario.General);
        Assert.Equal(CpuCStatesVerdict.DisabledReconsiderReenable, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Disabled_with_prior_spikes_is_a_reasonable_informed_tradeoff()
    {
        var a = CpuCStatesAdvisor.Advise(cStatesEnabled: false, latencySpikesObserved: true, UsageScenario.Competitive);
        Assert.Equal(CpuCStatesVerdict.DisabledKeptReasonable, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Scenario_is_echoed_back()
    {
        var a = CpuCStatesAdvisor.Advise(true, false, UsageScenario.Streaming);
        Assert.Equal(UsageScenario.Streaming, a.Scenario);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var enabled in new[] { true, false })
            foreach (var spikes in new[] { true, false })
                foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive,
                             UsageScenario.Streaming, UsageScenario.Mixed })
                {
                    var advice = CpuCStatesAdvisor.Advise(enabled, spikes, scenario).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
