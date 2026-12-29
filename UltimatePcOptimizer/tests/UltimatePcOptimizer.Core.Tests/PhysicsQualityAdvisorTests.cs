using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class PhysicsQualityAdvisorTests
{
    [Fact]
    public void Advanced_gpu_physics_high_suggests_standard()
    {
        var a = PhysicsQualityAdvisor.Advise(PhysicsQualityLevel.High, cpuBound: false, advancedGpuPhysicsEnabled: true);
        Assert.Equal(PhysicsQualityVerdict.AdvancedGpuPhysicsHeavyConsiderStandard, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Advanced_gpu_physics_takes_priority_over_cpu_bound()
    {
        var a = PhysicsQualityAdvisor.Advise(PhysicsQualityLevel.High, cpuBound: true, advancedGpuPhysicsEnabled: true);
        Assert.Equal(PhysicsQualityVerdict.AdvancedGpuPhysicsHeavyConsiderStandard, a.Verdict);
    }

    [Fact]
    public void Cpu_bound_high_without_gpu_physics_lowers()
    {
        var a = PhysicsQualityAdvisor.Advise(PhysicsQualityLevel.High, cpuBound: true, advancedGpuPhysicsEnabled: false);
        Assert.Equal(PhysicsQualityVerdict.LowerForCpuBoundInPhysicsScenes, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Cpu_bound_medium_is_modest()
    {
        var a = PhysicsQualityAdvisor.Advise(PhysicsQualityLevel.Medium, cpuBound: true, advancedGpuPhysicsEnabled: false);
        Assert.Equal(PhysicsQualityVerdict.LowerableModest, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Low_is_cosmetic()
    {
        var a = PhysicsQualityAdvisor.Advise(PhysicsQualityLevel.Low, cpuBound: false, advancedGpuPhysicsEnabled: false);
        Assert.Equal(PhysicsQualityVerdict.LowCosmeticRaiseIfHeadroom, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void High_not_bound_no_gpu_physics_is_kept()
    {
        var a = PhysicsQualityAdvisor.Advise(PhysicsQualityLevel.High, cpuBound: false, advancedGpuPhysicsEnabled: false);
        Assert.Equal(PhysicsQualityVerdict.ReasonableKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Unknown_gives_no_advice()
    {
        var a = PhysicsQualityAdvisor.Advise(PhysicsQualityLevel.Unknown, cpuBound: true, advancedGpuPhysicsEnabled: true);
        Assert.Equal(PhysicsQualityVerdict.UnknownCannotJudge, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Change_only_for_heavy_high_cases_and_never_promises_fps()
    {
        foreach (PhysicsQualityLevel level in System.Enum.GetValues(typeof(PhysicsQualityLevel)))
            foreach (var cpuBound in new[] { true, false })
                foreach (var gpuPhysics in new[] { true, false })
                {
                    var a = PhysicsQualityAdvisor.Advise(level, cpuBound, gpuPhysics);
                    bool expectChange = level == PhysicsQualityLevel.High && (gpuPhysics || cpuBound);
                    Assert.Equal(expectChange, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
