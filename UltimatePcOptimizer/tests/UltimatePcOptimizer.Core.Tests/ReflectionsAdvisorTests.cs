using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ReflectionsAdvisorTests
{
    [Fact]
    public void Ray_traced_and_gpu_bound_lowers_to_ssr()
    {
        var a = ReflectionsAdvisor.Advise(ReflectionsMethod.RayTraced, gpuBoundWantsMoreFrames: true);
        Assert.Equal(ReflectionsVerdict.LowerFromRayTracedExpensive, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("SSR", a.Advice);
    }

    [Fact]
    public void Ray_traced_with_headroom_keeps()
    {
        var a = ReflectionsAdvisor.Advise(ReflectionsMethod.RayTraced, gpuBoundWantsMoreFrames: false);
        Assert.Equal(ReflectionsVerdict.RayTracedKeepWithHeadroom, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Ssr_is_balanced_modest_lever_regardless_of_gpu(bool gpuBound)
    {
        var a = ReflectionsAdvisor.Advise(ReflectionsMethod.Ssr, gpuBound);
        Assert.Equal(ReflectionsVerdict.SsrBalancedModestLever, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Cubemap_is_cheap_fine(bool gpuBound)
    {
        var a = ReflectionsAdvisor.Advise(ReflectionsMethod.Cubemap, gpuBound);
        Assert.Equal(ReflectionsVerdict.CubemapCheapFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Off_is_optional_enable(bool gpuBound)
    {
        var a = ReflectionsAdvisor.Advise(ReflectionsMethod.Off, gpuBound);
        Assert.Equal(ReflectionsVerdict.OffOptionalEnable, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (ReflectionsMethod method in System.Enum.GetValues(typeof(ReflectionsMethod)))
            foreach (var gpuBound in new[] { true, false })
            {
                var advice = ReflectionsAdvisor.Advise(method, gpuBound).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
