using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ParticleQualityAdvisorTests
{
    [Fact]
    public void Competitive_high_flags_visibility_clutter()
    {
        var a = ParticleQualityAdvisor.Advise(ParticleQualityLevel.High, gpuBound: false, UsageScenario.Competitive);
        Assert.Equal(ParticleQualityVerdict.HighCluttersVisibilityConsiderLower, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Competitive_clutter_takes_priority_over_gpu_bound()
    {
        var a = ParticleQualityAdvisor.Advise(ParticleQualityLevel.High, gpuBound: true, UsageScenario.Competitive);
        Assert.Equal(ParticleQualityVerdict.HighCluttersVisibilityConsiderLower, a.Verdict);
    }

    [Fact]
    public void Gpu_bound_high_lowers()
    {
        var a = ParticleQualityAdvisor.Advise(ParticleQualityLevel.High, gpuBound: true, UsageScenario.General);
        Assert.Equal(ParticleQualityVerdict.LowerForBoundGpu, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Gpu_bound_medium_is_modest_optional()
    {
        var a = ParticleQualityAdvisor.Advise(ParticleQualityLevel.Medium, gpuBound: true, UsageScenario.General);
        Assert.Equal(ParticleQualityVerdict.LowerableModestIfEffectScenesDip, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Low_is_cosmetic()
    {
        var a = ParticleQualityAdvisor.Advise(ParticleQualityLevel.Low, gpuBound: false, UsageScenario.General);
        Assert.Equal(ParticleQualityVerdict.LowCosmeticRaiseIfHeadroom, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void High_not_bound_non_competitive_is_kept()
    {
        var a = ParticleQualityAdvisor.Advise(ParticleQualityLevel.High, gpuBound: false, UsageScenario.Streaming);
        Assert.Equal(ParticleQualityVerdict.ReasonableKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Unknown_gives_no_advice()
    {
        var a = ParticleQualityAdvisor.Advise(ParticleQualityLevel.Unknown, gpuBound: true, UsageScenario.Competitive);
        Assert.Equal(ParticleQualityVerdict.UnknownCannotJudge, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (ParticleQualityLevel level in System.Enum.GetValues(typeof(ParticleQualityLevel)))
            foreach (var bound in new[] { true, false })
                foreach (UsageScenario scenario in System.Enum.GetValues(typeof(UsageScenario)))
                {
                    var advice = ParticleQualityAdvisor.Advise(level, bound, scenario).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
