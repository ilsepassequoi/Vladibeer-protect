using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class GpuPreferenceAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Single_gpu_has_nothing_to_assign(bool assignedIgnored)
    {
        var a = GpuPreferenceAdvisor.Advise(
            hybridGraphics: false, gameAssignedHighPerformance: assignedIgnored, UsageScenario.Competitive);
        Assert.Equal(GpuPreferenceVerdict.SingleGpuNothingToDo, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Hybrid_not_assigned_is_a_real_fix_to_suggest()
    {
        var a = GpuPreferenceAdvisor.Advise(
            hybridGraphics: true, gameAssignedHighPerformance: false, UsageScenario.Mixed);
        Assert.Equal(GpuPreferenceVerdict.HybridAssignHighPerformance, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("pas un placebo", a.Advice);
        Assert.Contains("autonomie", a.Advice); // contrepartie batterie annoncée
    }

    [Fact]
    public void Hybrid_already_assigned_needs_no_change()
    {
        var a = GpuPreferenceAdvisor.Advise(
            hybridGraphics: true, gameAssignedHighPerformance: true, UsageScenario.General);
        Assert.Equal(GpuPreferenceVerdict.HybridAlreadyHighPerformance, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Competitive_adds_priority_note_when_suggesting()
    {
        var comp = GpuPreferenceAdvisor.Advise(true, false, UsageScenario.Competitive).Advice;
        var general = GpuPreferenceAdvisor.Advise(true, false, UsageScenario.General).Advice;
        Assert.Contains("priorité", comp);
        Assert.DoesNotContain("priorité", general);
    }

    [Fact]
    public void Never_promises_fps_across_all_states_and_scenarios()
    {
        foreach (var hybrid in new[] { true, false })
            foreach (var assigned in new[] { true, false })
                foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive,
                             UsageScenario.Streaming, UsageScenario.Mixed })
                {
                    var advice = GpuPreferenceAdvisor.Advise(hybrid, assigned, scenario).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
