using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class SpatialAudioAdvisorTests
{
    private static readonly UsageScenario[] Scenarios =
    {
        UsageScenario.General, UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.Mixed
    };

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Competitive)]
    public void Speakers_stereo_is_fine(UsageScenario scenario)
    {
        var a = SpatialAudioAdvisor.Advise(usingHeadphones: false, SpatialAudioMode.Off, scenario);
        Assert.Equal(SpatialAudioVerdict.SpeakersStereoFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(SpatialAudioMode.WindowsSonic)]
    [InlineData(SpatialAudioMode.ThirdPartyVirtualizer)]
    public void Speakers_with_headphone_virtualization_should_be_disabled(SpatialAudioMode mode)
    {
        var a = SpatialAudioAdvisor.Advise(usingHeadphones: false, mode, UsageScenario.General);
        Assert.Equal(SpatialAudioVerdict.SpeakersSpatialNotApplicable, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("enceintes", a.Advice);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Streaming)]
    [InlineData(UsageScenario.Mixed)]
    public void Headphones_stereo_is_a_valid_baseline(UsageScenario scenario)
    {
        var a = SpatialAudioAdvisor.Advise(usingHeadphones: true, SpatialAudioMode.Off, scenario);
        Assert.Equal(SpatialAudioVerdict.HeadphonesStereoBaselineFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("base neutre", a.Advice);
    }

    [Fact]
    public void Headphones_stereo_in_competitive_mentions_constancy()
    {
        var a = SpatialAudioAdvisor.Advise(true, SpatialAudioMode.Off, UsageScenario.Competitive);
        Assert.Contains("compétition", a.Advice);
    }

    [Theory]
    [InlineData(SpatialAudioMode.WindowsSonic)]
    [InlineData(SpatialAudioMode.ThirdPartyVirtualizer)]
    public void Headphones_spatial_is_try_by_ear(SpatialAudioMode mode)
    {
        var a = SpatialAudioAdvisor.Advise(usingHeadphones: true, mode, UsageScenario.General);
        Assert.Equal(SpatialAudioVerdict.HeadphonesSpatialTryByEar, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Third_party_virtualizer_mentions_it_is_often_paid()
    {
        var a = SpatialAudioAdvisor.Advise(true, SpatialAudioMode.ThirdPartyVirtualizer, UsageScenario.Mixed);
        Assert.Contains("payant", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_states()
    {
        foreach (var headphones in new[] { true, false })
            foreach (var mode in new[]
                     {
                         SpatialAudioMode.Off, SpatialAudioMode.WindowsSonic, SpatialAudioMode.ThirdPartyVirtualizer
                     })
                foreach (var s in Scenarios)
                {
                    var advice = SpatialAudioAdvisor.Advise(headphones, mode, s).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
