using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ShadowQualityAdvisorTests
{
    [Fact]
    public void Gpu_bound_ultra_drops_to_high()
    {
        var a = ShadowQualityAdvisor.Advise(ShadowQualityLevel.Ultra, gpuBoundWantsMoreFrames: true);
        Assert.Equal(ShadowQualityVerdict.LowerFromUltraBigRecovery, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Gpu_bound_high_drops_to_medium()
    {
        var a = ShadowQualityAdvisor.Advise(ShadowQualityLevel.High, gpuBoundWantsMoreFrames: true);
        Assert.Equal(ShadowQualityVerdict.LowerFromHighModest, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(ShadowQualityLevel.Medium)]
    [InlineData(ShadowQualityLevel.Low)]
    [InlineData(ShadowQualityLevel.Off)]
    public void Gpu_bound_already_low_looks_elsewhere(ShadowQualityLevel level)
    {
        var a = ShadowQualityAdvisor.Advise(level, gpuBoundWantsMoreFrames: true);
        Assert.Equal(ShadowQualityVerdict.AlreadyLowLookElsewhere, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Ultra_without_pressure_is_diminishing_returns()
    {
        var a = ShadowQualityAdvisor.Advise(ShadowQualityLevel.Ultra, gpuBoundWantsMoreFrames: false);
        Assert.Equal(ShadowQualityVerdict.UltraDiminishingReturns, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(ShadowQualityLevel.High)]
    [InlineData(ShadowQualityLevel.Medium)]
    public void Balanced_levels_are_kept(ShadowQualityLevel level)
    {
        var a = ShadowQualityAdvisor.Advise(level, gpuBoundWantsMoreFrames: false);
        Assert.Equal(ShadowQualityVerdict.BalancedKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(ShadowQualityLevel.Low)]
    [InlineData(ShadowQualityLevel.Off)]
    public void Low_without_pressure_is_optional_raise(ShadowQualityLevel level)
    {
        var a = ShadowQualityAdvisor.Advise(level, gpuBoundWantsMoreFrames: false);
        Assert.Equal(ShadowQualityVerdict.LowLooksFlatOptionalRaise, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (ShadowQualityLevel level in System.Enum.GetValues(typeof(ShadowQualityLevel)))
            foreach (var gpuBound in new[] { true, false })
            {
                var advice = ShadowQualityAdvisor.Advise(level, gpuBound).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
