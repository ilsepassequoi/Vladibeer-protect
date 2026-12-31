using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class WaterQualityAdvisorTests
{
    [Fact]
    public void Gpu_bound_high_lowers()
    {
        var a = WaterQualityAdvisor.Advise(WaterQualityLevel.High, gpuBound: true);
        Assert.Equal(WaterQualityVerdict.LowerForBoundInWaterScenes, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Gpu_bound_medium_is_modest()
    {
        var a = WaterQualityAdvisor.Advise(WaterQualityLevel.Medium, gpuBound: true);
        Assert.Equal(WaterQualityVerdict.LowerableModest, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Low_is_cosmetic()
    {
        var a = WaterQualityAdvisor.Advise(WaterQualityLevel.Low, gpuBound: false);
        Assert.Equal(WaterQualityVerdict.LowCosmeticRaiseIfHeadroom, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void High_not_bound_is_kept()
    {
        var a = WaterQualityAdvisor.Advise(WaterQualityLevel.High, gpuBound: false);
        Assert.Equal(WaterQualityVerdict.ReasonableKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Unknown_gives_no_advice()
    {
        var a = WaterQualityAdvisor.Advise(WaterQualityLevel.Unknown, gpuBound: true);
        Assert.Equal(WaterQualityVerdict.UnknownCannotJudge, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Only_suggests_change_for_gpu_bound_high_and_never_promises_fps()
    {
        foreach (WaterQualityLevel level in System.Enum.GetValues(typeof(WaterQualityLevel)))
            foreach (var gpuBound in new[] { true, false })
            {
                var a = WaterQualityAdvisor.Advise(level, gpuBound);
                Assert.Equal(gpuBound && level == WaterQualityLevel.High, a.ChangeSuggested);
                Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
            }
    }
}
