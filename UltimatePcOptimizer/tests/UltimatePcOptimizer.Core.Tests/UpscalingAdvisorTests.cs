using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class UpscalingAdvisorTests
{
    [Fact]
    public void Not_supported_has_nothing_to_enable()
    {
        var a = UpscalingAdvisor.Advise(gameSupportsUpscaling: false, gpuBound: true,
            UpscalingQualityMode.Off, UsageScenario.Competitive);
        Assert.Equal(UpscalingVerdict.NotSupportedByGame, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UpscalingQualityMode.Off)]
    [InlineData(UpscalingQualityMode.Quality)]
    [InlineData(UpscalingQualityMode.Performance)]
    public void Cpu_bound_expects_limited_gain(UpscalingQualityMode mode)
    {
        var a = UpscalingAdvisor.Advise(gameSupportsUpscaling: true, gpuBound: false, mode, UsageScenario.General);
        Assert.Equal(UpscalingVerdict.SupportedCpuBoundLimited, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("CPU", a.Advice);
    }

    [Fact]
    public void Gpu_bound_off_suggests_quality_mode()
    {
        var a = UpscalingAdvisor.Advise(gameSupportsUpscaling: true, gpuBound: true,
            UpscalingQualityMode.Off, UsageScenario.General);
        Assert.Equal(UpscalingVerdict.SupportedOffTryQuality, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("pas un " + "placebo", a.Advice);
    }

    [Theory]
    [InlineData(UpscalingQualityMode.Quality)]
    [InlineData(UpscalingQualityMode.Balanced)]
    public void Quality_preserving_modes_are_a_good_balance(UpscalingQualityMode mode)
    {
        var a = UpscalingAdvisor.Advise(true, true, mode, UsageScenario.General);
        Assert.Equal(UpscalingVerdict.EnabledQualityGoodChoice, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UpscalingQualityMode.Performance)]
    [InlineData(UpscalingQualityMode.UltraPerformance)]
    public void Aggressive_modes_are_a_quality_tradeoff(UpscalingQualityMode mode)
    {
        var a = UpscalingAdvisor.Advise(true, true, mode, UsageScenario.General);
        Assert.Equal(UpscalingVerdict.EnabledAggressiveModeTradeoff, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("molle", a.Advice);
    }

    [Fact]
    public void Competitive_adds_frame_generation_latency_note_when_gpu_bound()
    {
        var comp = UpscalingAdvisor.Advise(true, true, UpscalingQualityMode.Off, UsageScenario.Competitive).Advice;
        var general = UpscalingAdvisor.Advise(true, true, UpscalingQualityMode.Off, UsageScenario.General).Advice;
        Assert.Contains("génération d'images", comp);
        Assert.DoesNotContain("génération d'images", general);
    }

    [Fact]
    public void Never_promises_fps_across_all_states_and_scenarios()
    {
        foreach (var supported in new[] { true, false })
            foreach (var gpuBound in new[] { true, false })
                foreach (var mode in new[] { UpscalingQualityMode.Off, UpscalingQualityMode.Quality,
                             UpscalingQualityMode.Balanced, UpscalingQualityMode.Performance,
                             UpscalingQualityMode.UltraPerformance })
                    foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive,
                                 UsageScenario.Streaming, UsageScenario.Mixed })
                    {
                        var advice = UpscalingAdvisor.Advise(supported, gpuBound, mode, scenario).Advice;
                        Assert.False(string.IsNullOrWhiteSpace(advice));
                        Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                    }
    }
}
