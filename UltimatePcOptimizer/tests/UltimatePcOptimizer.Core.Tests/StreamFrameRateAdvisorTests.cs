using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class StreamFrameRateAdvisorTests
{
    [Fact]
    public void Sixty_starved_drops_to_thirty()
    {
        var a = StreamFrameRateAdvisor.Advise(StreamFrameRate.Sixty, fastMotionContent: true, bitrateTooLowForSixty: true);
        Assert.Equal(StreamFrameRateVerdict.DropToThirtyForStarvedBitrate, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Sixty_well_fed_is_kept()
    {
        var a = StreamFrameRateAdvisor.Advise(StreamFrameRate.Sixty, fastMotionContent: true, bitrateTooLowForSixty: false);
        Assert.Equal(StreamFrameRateVerdict.SixtyWellFedKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Thirty_fast_motion_with_bitrate_suggests_sixty()
    {
        var a = StreamFrameRateAdvisor.Advise(StreamFrameRate.Thirty, fastMotionContent: true, bitrateTooLowForSixty: false);
        Assert.Equal(StreamFrameRateVerdict.ConsiderSixtyForFastMotion, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Thirty_fast_motion_without_bitrate_stays_thirty()
    {
        var a = StreamFrameRateAdvisor.Advise(StreamFrameRate.Thirty, fastMotionContent: true, bitrateTooLowForSixty: true);
        Assert.Equal(StreamFrameRateVerdict.ThirtyCorrectRaiseBitrateFirst, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Thirty_slow_content_is_fine()
    {
        var a = StreamFrameRateAdvisor.Advise(StreamFrameRate.Thirty, fastMotionContent: false, bitrateTooLowForSixty: false);
        Assert.Equal(StreamFrameRateVerdict.ThirtyFineForContent, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Unknown_gives_no_advice()
    {
        var a = StreamFrameRateAdvisor.Advise(StreamFrameRate.Unknown, fastMotionContent: true, bitrateTooLowForSixty: true);
        Assert.Equal(StreamFrameRateVerdict.UnknownCannotJudge, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Change_only_in_two_cases_and_never_promises_game_fps()
    {
        foreach (StreamFrameRate rate in System.Enum.GetValues(typeof(StreamFrameRate)))
            foreach (var fast in new[] { true, false })
                foreach (var starved in new[] { true, false })
                {
                    var a = StreamFrameRateAdvisor.Advise(rate, fast, starved);
                    bool expectChange =
                        (rate == StreamFrameRate.Sixty && starved) ||
                        (rate == StreamFrameRate.Thirty && fast && !starved);
                    Assert.Equal(expectChange, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
