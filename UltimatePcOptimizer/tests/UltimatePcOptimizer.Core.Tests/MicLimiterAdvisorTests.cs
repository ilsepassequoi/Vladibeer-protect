using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MicLimiterAdvisorTests
{
    [Fact]
    public void Limiter_squashing_speech_raises_ceiling()
    {
        var a = MicLimiterAdvisor.Advise(limiterEnabled: true, peaksClipping: false, limiterSquashingNormalSpeech: true);
        Assert.Equal(MicLimiterVerdict.RaiseCeilingLimiterTooLow, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Squashing_takes_priority_over_clipping()
    {
        var a = MicLimiterAdvisor.Advise(limiterEnabled: true, peaksClipping: true, limiterSquashingNormalSpeech: true);
        Assert.Equal(MicLimiterVerdict.RaiseCeilingLimiterTooLow, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Enabled_but_still_clipping_tightens_ceiling()
    {
        var a = MicLimiterAdvisor.Advise(limiterEnabled: true, peaksClipping: true, limiterSquashingNormalSpeech: false);
        Assert.Equal(MicLimiterVerdict.TightenCeilingStillClipping, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Well_set_limiter_is_kept()
    {
        var a = MicLimiterAdvisor.Advise(limiterEnabled: true, peaksClipping: false, limiterSquashingNormalSpeech: false);
        Assert.Equal(MicLimiterVerdict.LimiterWellSet, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void No_limiter_with_clipping_suggests_one()
    {
        var a = MicLimiterAdvisor.Advise(limiterEnabled: false, peaksClipping: true, limiterSquashingNormalSpeech: false);
        Assert.Equal(MicLimiterVerdict.ConsiderLimiterForPeaks, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void No_limiter_no_clipping_is_optional()
    {
        var a = MicLimiterAdvisor.Advise(limiterEnabled: false, peaksClipping: false, limiterSquashingNormalSpeech: false);
        Assert.Equal(MicLimiterVerdict.NoLimiterStrictlyNeeded, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Squashing_flag_ignored_when_limiter_disabled()
    {
        // No limiter means it cannot be squashing speech; the clipping axis decides.
        var a = MicLimiterAdvisor.Advise(limiterEnabled: false, peaksClipping: false, limiterSquashingNormalSpeech: true);
        Assert.Equal(MicLimiterVerdict.NoLimiterStrictlyNeeded, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Change_matches_expected_and_never_promises_fps()
    {
        foreach (var enabled in new[] { true, false })
            foreach (var clipping in new[] { true, false })
                foreach (var squashing in new[] { true, false })
                {
                    var a = MicLimiterAdvisor.Advise(enabled, clipping, squashing);
                    bool expectChange = enabled ? (squashing || clipping) : clipping;
                    Assert.Equal(expectChange, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
