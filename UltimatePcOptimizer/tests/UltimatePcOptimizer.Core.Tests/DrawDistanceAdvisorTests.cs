using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class DrawDistanceAdvisorTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void Competitive_visibility_keeps_high(bool cpuBound, bool atMax)
    {
        var a = DrawDistanceAdvisor.Advise(cpuBoundWantsMoreFrames: cpuBound, atMaxDistance: atMax,
            competitiveNeedsVisibility: true);
        Assert.Equal(DrawDistanceVerdict.KeepHighForVisibility, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Cpu_bound_at_max_lowers_big_lever()
    {
        var a = DrawDistanceAdvisor.Advise(true, atMaxDistance: true, competitiveNeedsVisibility: false);
        Assert.Equal(DrawDistanceVerdict.LowerFromMaxCpuLever, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Cpu_bound_below_max_lowers_modestly()
    {
        var a = DrawDistanceAdvisor.Advise(true, atMaxDistance: false, competitiveNeedsVisibility: false);
        Assert.Equal(DrawDistanceVerdict.LowerFurtherModest, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Max_not_cpu_bound_looks_elsewhere()
    {
        var a = DrawDistanceAdvisor.Advise(false, atMaxDistance: true, competitiveNeedsVisibility: false);
        Assert.Equal(DrawDistanceVerdict.MaxNotCpuBoundLookElsewhere, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Below_max_not_cpu_bound_can_raise()
    {
        var a = DrawDistanceAdvisor.Advise(false, atMaxDistance: false, competitiveNeedsVisibility: false);
        Assert.Equal(DrawDistanceVerdict.BelowMaxCanRaise, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var cpuBound in new[] { true, false })
            foreach (var atMax in new[] { true, false })
                foreach (var competitive in new[] { true, false })
                {
                    var advice = DrawDistanceAdvisor.Advise(cpuBound, atMax, competitive).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
