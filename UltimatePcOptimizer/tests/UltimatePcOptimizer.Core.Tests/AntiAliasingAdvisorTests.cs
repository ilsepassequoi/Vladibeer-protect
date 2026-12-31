using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class AntiAliasingAdvisorTests
{
    [Fact]
    public void Gpu_bound_with_msaa_suggests_lowering()
    {
        var a = AntiAliasingAdvisor.Advise(AntiAliasingMethod.Msaa, gpuBoundWantsMoreFrames: true);
        Assert.Equal(AntiAliasingVerdict.LowerFromExpensiveMsaa, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Gpu_bound_with_off_looks_elsewhere()
    {
        var a = AntiAliasingAdvisor.Advise(AntiAliasingMethod.Off, gpuBoundWantsMoreFrames: true);
        Assert.Equal(AntiAliasingVerdict.AlreadyOffLookElsewhere, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(AntiAliasingMethod.Fxaa)]
    [InlineData(AntiAliasingMethod.Smaa)]
    [InlineData(AntiAliasingMethod.Taa)]
    [InlineData(AntiAliasingMethod.DlaaOrDlssAa)]
    public void Gpu_bound_with_cheap_aa_looks_elsewhere(AntiAliasingMethod method)
    {
        var a = AntiAliasingAdvisor.Advise(method, gpuBoundWantsMoreFrames: true);
        Assert.Equal(AntiAliasingVerdict.CheapAaLookElsewhere, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Off_without_chasing_frames_expects_jaggies()
    {
        var a = AntiAliasingAdvisor.Advise(AntiAliasingMethod.Off, gpuBoundWantsMoreFrames: false);
        Assert.Equal(AntiAliasingVerdict.OffExpectJaggies, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Fxaa_suggests_smaa()
    {
        var a = AntiAliasingAdvisor.Advise(AntiAliasingMethod.Fxaa, gpuBoundWantsMoreFrames: false);
        Assert.Equal(AntiAliasingVerdict.FxaaBlursPreferSmaa, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("SMAA", a.Advice);
    }

    [Fact]
    public void Msaa_without_chasing_frames_is_informational()
    {
        var a = AntiAliasingAdvisor.Advise(AntiAliasingMethod.Msaa, gpuBoundWantsMoreFrames: false);
        Assert.Equal(AntiAliasingVerdict.MsaaExpensiveConsiderCheaper, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(AntiAliasingMethod.Smaa)]
    [InlineData(AntiAliasingMethod.Taa)]
    [InlineData(AntiAliasingMethod.DlaaOrDlssAa)]
    public void Balanced_methods_are_kept(AntiAliasingMethod method)
    {
        var a = AntiAliasingAdvisor.Advise(method, gpuBoundWantsMoreFrames: false);
        Assert.Equal(AntiAliasingVerdict.GoodBalanceKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (AntiAliasingMethod method in System.Enum.GetValues(typeof(AntiAliasingMethod)))
            foreach (var gpuBound in new[] { true, false })
            {
                var advice = AntiAliasingAdvisor.Advise(method, gpuBound).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
