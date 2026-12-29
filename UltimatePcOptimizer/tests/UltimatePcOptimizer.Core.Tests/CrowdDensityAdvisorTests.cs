using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class CrowdDensityAdvisorTests
{
    [Fact]
    public void Cpu_bound_high_lowers()
    {
        var a = CrowdDensityAdvisor.Advise(CrowdDensityLevel.High, cpuBound: true);
        Assert.Equal(CrowdDensityVerdict.LowerForCpuBoundInCrowds, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Cpu_bound_medium_is_modest()
    {
        var a = CrowdDensityAdvisor.Advise(CrowdDensityLevel.Medium, cpuBound: true);
        Assert.Equal(CrowdDensityVerdict.LowerableModest, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Low_is_immersion()
    {
        var a = CrowdDensityAdvisor.Advise(CrowdDensityLevel.Low, cpuBound: false);
        Assert.Equal(CrowdDensityVerdict.LowImmersionRaiseIfHeadroom, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void High_not_bound_is_kept()
    {
        var a = CrowdDensityAdvisor.Advise(CrowdDensityLevel.High, cpuBound: false);
        Assert.Equal(CrowdDensityVerdict.ReasonableKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Unknown_gives_no_advice()
    {
        var a = CrowdDensityAdvisor.Advise(CrowdDensityLevel.Unknown, cpuBound: true);
        Assert.Equal(CrowdDensityVerdict.UnknownCannotJudge, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Only_suggests_change_for_cpu_bound_high_and_never_promises_fps()
    {
        foreach (CrowdDensityLevel level in System.Enum.GetValues(typeof(CrowdDensityLevel)))
            foreach (var cpuBound in new[] { true, false })
            {
                var a = CrowdDensityAdvisor.Advise(level, cpuBound);
                Assert.Equal(cpuBound && level == CrowdDensityLevel.High, a.ChangeSuggested);
                Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
            }
    }
}
