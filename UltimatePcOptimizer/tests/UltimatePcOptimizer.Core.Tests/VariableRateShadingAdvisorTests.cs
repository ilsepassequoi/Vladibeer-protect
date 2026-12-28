using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class VariableRateShadingAdvisorTests
{
    [Theory]
    [InlineData(VrsSetting.Quality)]
    [InlineData(VrsSetting.Performance)]
    public void Visible_artifacts_reduce_or_disable(VrsSetting setting)
    {
        var a = VariableRateShadingAdvisor.Advise(setting, gpuBound: true, visibleArtifacts: true);
        Assert.Equal(VariableRateShadingVerdict.ReduceOrDisableForArtifacts, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Off_and_gpu_bound_suggests_quality()
    {
        var a = VariableRateShadingAdvisor.Advise(VrsSetting.Off, gpuBound: true, visibleArtifacts: false);
        Assert.Equal(VariableRateShadingVerdict.EnableQualityForBoundGpu, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Off_and_not_bound_is_fine()
    {
        var a = VariableRateShadingAdvisor.Advise(VrsSetting.Off, gpuBound: false, visibleArtifacts: false);
        Assert.Equal(VariableRateShadingVerdict.OffFineNotBound, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Quality_without_artifacts_is_kept(bool gpuBound)
    {
        var a = VariableRateShadingAdvisor.Advise(VrsSetting.Quality, gpuBound, visibleArtifacts: false);
        Assert.Equal(VariableRateShadingVerdict.QualityReasonableKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Performance_under_constraint_is_acceptable()
    {
        var a = VariableRateShadingAdvisor.Advise(VrsSetting.Performance, gpuBound: true, visibleArtifacts: false);
        Assert.Equal(VariableRateShadingVerdict.PerformanceAcceptableUnderConstraint, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Performance_without_bound_steps_to_quality()
    {
        var a = VariableRateShadingAdvisor.Advise(VrsSetting.Performance, gpuBound: false, visibleArtifacts: false);
        Assert.Equal(VariableRateShadingVerdict.PerformanceUnneededStepToQuality, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Unknown_gives_no_advice()
    {
        var a = VariableRateShadingAdvisor.Advise(VrsSetting.Unknown, gpuBound: true, visibleArtifacts: true);
        Assert.Equal(VariableRateShadingVerdict.UnknownCannotJudge, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (VrsSetting setting in System.Enum.GetValues(typeof(VrsSetting)))
            foreach (var bound in new[] { true, false })
                foreach (var artifacts in new[] { true, false })
                {
                    var advice = VariableRateShadingAdvisor.Advise(setting, bound, artifacts).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
