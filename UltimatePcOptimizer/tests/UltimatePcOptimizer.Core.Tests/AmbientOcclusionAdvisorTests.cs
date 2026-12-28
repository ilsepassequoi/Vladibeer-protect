using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class AmbientOcclusionAdvisorTests
{
    [Fact]
    public void Gpu_bound_rtao_lowers_to_screen_space()
    {
        var a = AmbientOcclusionAdvisor.Advise(AmbientOcclusionMethod.Rtao, gpuBoundWantsMoreFrames: true);
        Assert.Equal(AmbientOcclusionVerdict.LowerFromRtaoExpensive, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Gpu_bound_off_is_minimal()
    {
        var a = AmbientOcclusionAdvisor.Advise(AmbientOcclusionMethod.Off, gpuBoundWantsMoreFrames: true);
        Assert.Equal(AmbientOcclusionVerdict.OffAlreadyMinimal, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(AmbientOcclusionMethod.Ssao)]
    [InlineData(AmbientOcclusionMethod.Hbao)]
    public void Gpu_bound_screen_space_is_small_lever(AmbientOcclusionMethod method)
    {
        var a = AmbientOcclusionAdvisor.Advise(method, gpuBoundWantsMoreFrames: true);
        Assert.Equal(AmbientOcclusionVerdict.ScreenSpaceSmallLever, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Off_without_pressure_is_optional_enable()
    {
        var a = AmbientOcclusionAdvisor.Advise(AmbientOcclusionMethod.Off, gpuBoundWantsMoreFrames: false);
        Assert.Equal(AmbientOcclusionVerdict.OffFlatOptionalEnable, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Ssao_without_pressure_suggests_considering_hbao()
    {
        var a = AmbientOcclusionAdvisor.Advise(AmbientOcclusionMethod.Ssao, gpuBoundWantsMoreFrames: false);
        Assert.Equal(AmbientOcclusionVerdict.SsaoFineConsiderHbao, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Hbao_without_pressure_is_kept()
    {
        var a = AmbientOcclusionAdvisor.Advise(AmbientOcclusionMethod.Hbao, gpuBoundWantsMoreFrames: false);
        Assert.Equal(AmbientOcclusionVerdict.GoodBalanceKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Rtao_without_pressure_is_best_but_costly()
    {
        var a = AmbientOcclusionAdvisor.Advise(AmbientOcclusionMethod.Rtao, gpuBoundWantsMoreFrames: false);
        Assert.Equal(AmbientOcclusionVerdict.RtaoBestButCostly, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (AmbientOcclusionMethod method in System.Enum.GetValues(typeof(AmbientOcclusionMethod)))
            foreach (var gpuBound in new[] { true, false })
            {
                var advice = AmbientOcclusionAdvisor.Advise(method, gpuBound).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
