using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class DownsamplingAdvisorTests
{
    [Fact]
    public void Off_in_competitive_is_correct_no_change()
    {
        var a = DownsamplingAdvisor.Advise(downsamplingActive: false, gpuHasHeadroom: true, UsageScenario.Competitive);
        Assert.Equal(DownsamplingVerdict.OffCompetitiveCorrect, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Off_with_headroom_is_an_optional_image_choice()
    {
        var a = DownsamplingAdvisor.Advise(false, gpuHasHeadroom: true, UsageScenario.General);
        Assert.Equal(DownsamplingVerdict.OffHeadroomCouldImproveImage, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Off_without_headroom_is_kept()
    {
        var a = DownsamplingAdvisor.Advise(false, gpuHasHeadroom: false, UsageScenario.General);
        Assert.Equal(DownsamplingVerdict.OffNoHeadroomKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void On_in_competitive_is_reconsidered()
    {
        var a = DownsamplingAdvisor.Advise(true, gpuHasHeadroom: true, UsageScenario.Competitive);
        Assert.Equal(DownsamplingVerdict.OnCompetitiveReconsider, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void On_with_headroom_is_reasonable_no_change()
    {
        var a = DownsamplingAdvisor.Advise(true, gpuHasHeadroom: true, UsageScenario.Streaming);
        Assert.Equal(DownsamplingVerdict.OnWithHeadroomReasonable, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void On_without_headroom_is_costing_and_suggests_lightening()
    {
        var a = DownsamplingAdvisor.Advise(true, gpuHasHeadroom: false, UsageScenario.Mixed);
        Assert.Equal(DownsamplingVerdict.OnNoHeadroomCosting, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Dldsr_note_is_present_when_relevant()
    {
        var a = DownsamplingAdvisor.Advise(true, gpuHasHeadroom: false, UsageScenario.General);
        Assert.Contains("DLDSR", a.Advice);
    }

    [Fact]
    public void Scenario_is_echoed_back()
    {
        var a = DownsamplingAdvisor.Advise(false, false, UsageScenario.Streaming);
        Assert.Equal(UsageScenario.Streaming, a.Scenario);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var active in new[] { true, false })
            foreach (var headroom in new[] { true, false })
                foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive,
                             UsageScenario.Streaming, UsageScenario.Mixed })
                {
                    var advice = DownsamplingAdvisor.Advise(active, headroom, scenario).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
