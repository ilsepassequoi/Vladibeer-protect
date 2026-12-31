using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class LaunchOptionsAdvisorTests
{
    [Fact]
    public void No_options_needs_nothing()
    {
        var a = LaunchOptionsAdvisor.Advise(hasPriorityOrAffinityOptions: false, hasBehaviorOptions: false);
        Assert.Equal(LaunchOptionsVerdict.NoOptionsNothingNeeded, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Priority_affinity_options_should_be_removed()
    {
        var a = LaunchOptionsAdvisor.Advise(hasPriorityOrAffinityOptions: true, hasBehaviorOptions: false);
        Assert.Equal(LaunchOptionsVerdict.RemovePriorityAffinityOptions, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("-high", a.Advice);
        Assert.Contains("SACCADES", a.Advice);
    }

    [Fact]
    public void Behavior_only_options_are_fine()
    {
        var a = LaunchOptionsAdvisor.Advise(hasPriorityOrAffinityOptions: false, hasBehaviorOptions: true);
        Assert.Equal(LaunchOptionsVerdict.BehaviorOptionsFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("comportement", a.Advice);
    }

    [Fact]
    public void Both_keeps_behavior_and_removes_priority_affinity()
    {
        var a = LaunchOptionsAdvisor.Advise(hasPriorityOrAffinityOptions: true, hasBehaviorOptions: true);
        Assert.Equal(LaunchOptionsVerdict.RemovePriorityAffinityKeepBehavior, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("RETIREZ", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var priority in new[] { true, false })
            foreach (var behavior in new[] { true, false })
            {
                var advice = LaunchOptionsAdvisor.Advise(priority, behavior).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
