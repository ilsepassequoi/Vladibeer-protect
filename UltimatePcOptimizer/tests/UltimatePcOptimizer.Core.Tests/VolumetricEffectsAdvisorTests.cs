using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class VolumetricEffectsAdvisorTests
{
    [Fact]
    public void High_and_gpu_bound_is_big_lever()
    {
        var a = VolumetricEffectsAdvisor.Advise(VolumetricQuality.High, gpuBoundWantsMoreFrames: true);
        Assert.Equal(VolumetricEffectsVerdict.LowerFromHighBigLever, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Medium_and_gpu_bound_is_modest_lower()
    {
        var a = VolumetricEffectsAdvisor.Advise(VolumetricQuality.Medium, gpuBoundWantsMoreFrames: true);
        Assert.Equal(VolumetricEffectsVerdict.LowerModest, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Low_and_gpu_bound_looks_elsewhere()
    {
        var a = VolumetricEffectsAdvisor.Advise(VolumetricQuality.Low, gpuBoundWantsMoreFrames: true);
        Assert.Equal(VolumetricEffectsVerdict.AlreadyLowLookElsewhere, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Off_and_gpu_bound_nothing_to_recover()
    {
        var a = VolumetricEffectsAdvisor.Advise(VolumetricQuality.Off, gpuBoundWantsMoreFrames: true);
        Assert.Equal(VolumetricEffectsVerdict.OffNothingToRecover, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Off_with_headroom_is_optional_enable()
    {
        var a = VolumetricEffectsAdvisor.Advise(VolumetricQuality.Off, gpuBoundWantsMoreFrames: false);
        Assert.Equal(VolumetricEffectsVerdict.OffOptionalEnable, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(VolumetricQuality.Low)]
    [InlineData(VolumetricQuality.Medium)]
    [InlineData(VolumetricQuality.High)]
    public void Active_with_headroom_keeps_for_atmosphere(VolumetricQuality q)
    {
        var a = VolumetricEffectsAdvisor.Advise(q, gpuBoundWantsMoreFrames: false);
        Assert.Equal(VolumetricEffectsVerdict.HeadroomKeepForAtmosphere, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (VolumetricQuality q in System.Enum.GetValues(typeof(VolumetricQuality)))
            foreach (var gpuBound in new[] { true, false })
            {
                var advice = VolumetricEffectsAdvisor.Advise(q, gpuBound).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
