using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class AmdAntiLagAdvisorTests
{
    [Fact]
    public void Non_amd_gpu_is_not_applicable()
    {
        var a = AmdAntiLagAdvisor.Advise(amdGpu: false, gpuBound: true, antiLagEnabled: false,
            UsageScenario.Competitive);
        Assert.Equal(AntiLagVerdict.NotAmdGpu, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("NVIDIA", a.Advice);
    }

    [Fact]
    public void Amd_but_not_gpu_bound_is_limited_no_change()
    {
        var a = AmdAntiLagAdvisor.Advise(amdGpu: true, gpuBound: false, antiLagEnabled: false,
            UsageScenario.Competitive);
        Assert.Equal(AntiLagVerdict.NotGpuBoundLimited, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Amd_gpu_bound_and_off_suggests_enabling()
    {
        var a = AmdAntiLagAdvisor.Advise(amdGpu: true, gpuBound: true, antiLagEnabled: false,
            UsageScenario.General);
        Assert.Equal(AntiLagVerdict.GpuBoundOffConsiderEnable, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Amd_gpu_bound_and_on_is_reasonable_no_change()
    {
        var a = AmdAntiLagAdvisor.Advise(amdGpu: true, gpuBound: true, antiLagEnabled: true,
            UsageScenario.General);
        Assert.Equal(AntiLagVerdict.EnabledReasonable, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Anti_lag_plus_anticheat_caveat_present_for_amd_cases()
    {
        foreach (var (gpuBound, enabled) in new[] { (true, false), (true, true), (false, false) })
        {
            var a = AmdAntiLagAdvisor.Advise(true, gpuBound, enabled, UsageScenario.General);
            Assert.Contains("Anti-Lag+", a.Advice);
        }
    }

    [Fact]
    public void Competitive_adds_a_note_when_suggesting_enable()
    {
        var general = AmdAntiLagAdvisor.Advise(true, true, false, UsageScenario.General);
        var competitive = AmdAntiLagAdvisor.Advise(true, true, false, UsageScenario.Competitive);
        Assert.DoesNotContain("En compétition", general.Advice);
        Assert.Contains("En compétition", competitive.Advice);
    }

    [Fact]
    public void Scenario_is_echoed_back()
    {
        var a = AmdAntiLagAdvisor.Advise(true, true, true, UsageScenario.Mixed);
        Assert.Equal(UsageScenario.Mixed, a.Scenario);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var amd in new[] { true, false })
            foreach (var gpuBound in new[] { true, false })
                foreach (var enabled in new[] { true, false })
                    foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive,
                                 UsageScenario.Streaming, UsageScenario.Mixed })
                    {
                        var advice = AmdAntiLagAdvisor.Advise(amd, gpuBound, enabled, scenario).Advice;
                        Assert.False(string.IsNullOrWhiteSpace(advice));
                        Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                    }
    }
}
