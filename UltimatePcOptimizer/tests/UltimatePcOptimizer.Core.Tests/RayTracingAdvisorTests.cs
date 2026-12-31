using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class RayTracingAdvisorTests
{
    [Theory]
    [InlineData(true, true, UsageScenario.Competitive)]
    [InlineData(false, false, UsageScenario.General)]
    public void Not_supported_needs_nothing(bool enabled, bool gpuBound, UsageScenario scenario)
    {
        var a = RayTracingAdvisor.Advise(supported: false, enabled: enabled,
            gpuBoundWantsMoreFrames: gpuBound, scenario: scenario);
        Assert.Equal(RayTracingVerdict.NotSupportedNothingToDo, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Competitive_enabled_suggests_disabling()
    {
        var a = RayTracingAdvisor.Advise(true, enabled: true, gpuBoundWantsMoreFrames: false, UsageScenario.Competitive);
        Assert.Equal(RayTracingVerdict.CompetitiveDisableForFrames, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Competitive_disabled_keeps_off()
    {
        var a = RayTracingAdvisor.Advise(true, enabled: false, gpuBoundWantsMoreFrames: false, UsageScenario.Competitive);
        Assert.Equal(RayTracingVerdict.CompetitiveKeepOff, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Gpu_bound_enabled_suggests_disabling_or_lowering()
    {
        var a = RayTracingAdvisor.Advise(true, enabled: true, gpuBoundWantsMoreFrames: true, UsageScenario.General);
        Assert.Equal(RayTracingVerdict.GpuBoundDisableOrLower, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("DLSS/FSR", a.Advice);
    }

    [Fact]
    public void Gpu_bound_disabled_keeps_off()
    {
        var a = RayTracingAdvisor.Advise(true, enabled: false, gpuBoundWantsMoreFrames: true, UsageScenario.General);
        Assert.Equal(RayTracingVerdict.GpuBoundKeepOff, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Headroom_enabled_is_fine()
    {
        var a = RayTracingAdvisor.Advise(true, enabled: true, gpuBoundWantsMoreFrames: false, UsageScenario.General);
        Assert.Equal(RayTracingVerdict.EnabledWithHeadroomFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Headroom_disabled_is_optional()
    {
        var a = RayTracingAdvisor.Advise(true, enabled: false, gpuBoundWantsMoreFrames: false, UsageScenario.Streaming);
        Assert.Equal(RayTracingVerdict.DisabledOptionalEnableWithUpscaling, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var supported in new[] { true, false })
            foreach (var enabled in new[] { true, false })
                foreach (var gpuBound in new[] { true, false })
                    foreach (UsageScenario scenario in System.Enum.GetValues(typeof(UsageScenario)))
                    {
                        var advice = RayTracingAdvisor.Advise(supported, enabled, gpuBound, scenario).Advice;
                        Assert.False(string.IsNullOrWhiteSpace(advice));
                        Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                    }
    }
}
