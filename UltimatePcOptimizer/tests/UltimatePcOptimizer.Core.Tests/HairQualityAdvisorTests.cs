using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class HairQualityAdvisorTests
{
    [Fact]
    public void Gpu_bound_strand_based_lowers()
    {
        var a = HairQualityAdvisor.Advise(HairQualityLevel.HighStrandBased, gpuBound: true);
        Assert.Equal(HairQualityVerdict.LowerStrandBasedForBoundGpu, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Gpu_bound_medium_is_modest()
    {
        var a = HairQualityAdvisor.Advise(HairQualityLevel.Medium, gpuBound: true);
        Assert.Equal(HairQualityVerdict.LowerableModest, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Low_is_cosmetic()
    {
        var a = HairQualityAdvisor.Advise(HairQualityLevel.Low, gpuBound: false);
        Assert.Equal(HairQualityVerdict.LowCosmeticRaiseIfHeadroom, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Strand_based_not_bound_is_kept()
    {
        var a = HairQualityAdvisor.Advise(HairQualityLevel.HighStrandBased, gpuBound: false);
        Assert.Equal(HairQualityVerdict.ReasonableKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Unknown_gives_no_advice()
    {
        var a = HairQualityAdvisor.Advise(HairQualityLevel.Unknown, gpuBound: true);
        Assert.Equal(HairQualityVerdict.UnknownCannotJudge, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Only_suggests_change_for_gpu_bound_strand_based_and_never_promises_fps()
    {
        foreach (HairQualityLevel level in System.Enum.GetValues(typeof(HairQualityLevel)))
            foreach (var gpuBound in new[] { true, false })
            {
                var a = HairQualityAdvisor.Advise(level, gpuBound);
                Assert.Equal(gpuBound && level == HairQualityLevel.HighStrandBased, a.ChangeSuggested);
                Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
            }
    }
}
