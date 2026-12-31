using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class StreamingBitrateAdvisorTests
{
    [Theory]
    [InlineData(StreamingPlatform.Twitch, 6000)]
    [InlineData(StreamingPlatform.YouTube, 51000)]
    [InlineData(StreamingPlatform.Generic, 10000)]
    public void PlatformMax_is_the_documented_ceiling(StreamingPlatform p, int expected)
        => Assert.Equal(expected, StreamingBitrateAdvisor.PlatformMax(p));

    [Theory]
    [InlineData(1080, 60, 9000)]
    [InlineData(1080, 30, 6000)]
    [InlineData(720, 60, 4500)]
    [InlineData(720, 30, 3500)]
    [InlineData(1440, 60, 18000)]
    [InlineData(2160, 60, 40000)]
    [InlineData(480, 30, 2500)]
    public void Baseline_follows_resolution_and_frame_rate(int height, int fps, int expected)
        => Assert.Equal(expected, StreamingBitrateAdvisor.BaselineKbps(height, fps));

    [Fact]
    public void Fifty_fps_counts_as_high_frame_rate()
    {
        Assert.Equal(9000, StreamingBitrateAdvisor.BaselineKbps(1080, 50));  // high
        Assert.Equal(6000, StreamingBitrateAdvisor.BaselineKbps(1080, 49));  // not high
    }

    [Fact]
    public void Twitch_caps_1080p60_and_says_so()
    {
        var a = StreamingBitrateAdvisor.Advise(1080, 60, StreamingPlatform.Twitch);

        Assert.True(a.CappedByPlatform);
        Assert.Equal(6000, a.SuggestedKbps);    // baseline 9000 capped to 6000
        Assert.Equal(6000, a.PlatformMaxKbps);
        Assert.Contains("plafonné", a.Note);
    }

    [Fact]
    public void YouTube_does_not_cap_1080p60()
    {
        var a = StreamingBitrateAdvisor.Advise(1080, 60, StreamingPlatform.YouTube);

        Assert.False(a.CappedByPlatform);
        Assert.Equal(9000, a.SuggestedKbps);
        Assert.DoesNotContain("plafonné", a.Note);
    }

    [Fact]
    public void Suggested_never_exceeds_platform_max()
    {
        foreach (var platform in new[] { StreamingPlatform.Twitch, StreamingPlatform.YouTube, StreamingPlatform.Generic })
        foreach (var (h, fps) in new[] { (2160, 60), (1440, 60), (1080, 60), (720, 30), (480, 30) })
        {
            var a = StreamingBitrateAdvisor.Advise(h, fps, platform);
            Assert.True(a.SuggestedKbps <= a.PlatformMaxKbps);
            Assert.True(a.SuggestedKbps > 0);
        }
    }

    [Fact]
    public void Exactly_at_the_ceiling_is_not_reported_as_capped()
    {
        // 1080p30 baseline is 6000, equal to Twitch's ceiling → used as-is, not "capped".
        var a = StreamingBitrateAdvisor.Advise(1080, 30, StreamingPlatform.Twitch);

        Assert.False(a.CappedByPlatform);
        Assert.Equal(6000, a.SuggestedKbps);
    }
}
