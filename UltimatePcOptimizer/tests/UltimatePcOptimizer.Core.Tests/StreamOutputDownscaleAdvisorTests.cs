using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class StreamOutputDownscaleAdvisorTests
{
    [Fact]
    public void Target_within_budget_is_sustainable()
    {
        var a = StreamOutputDownscaleAdvisor.Advise(1080, 60, StreamingPlatform.YouTube, availableVideoKbps: 20000);
        Assert.Equal(StreamFitVerdict.Sustainable, a.Verdict);
        Assert.Equal(1080, a.RecommendedHeightPx);
        Assert.Equal(60, a.RecommendedFps);
    }

    [Fact]
    public void Platform_cap_forces_a_downscale()
    {
        // Twitch plafonne à 6000 kbps ; 1080p60 ~ 9000 kbps ne tient pas.
        var a = StreamOutputDownscaleAdvisor.Advise(1080, 60, StreamingPlatform.Twitch, availableVideoKbps: 20000);
        Assert.Equal(StreamFitVerdict.DownscaleRecommended, a.Verdict);
        Assert.Equal(1080, a.RecommendedHeightPx); // 1080p30 ~ 6000 kbps tient pile
        Assert.Equal(30, a.RecommendedFps);
        Assert.Equal(6000, a.BudgetKbps);
    }

    [Fact]
    public void Low_upload_forces_a_bigger_downscale()
    {
        var a = StreamOutputDownscaleAdvisor.Advise(1080, 60, StreamingPlatform.Generic, availableVideoKbps: 4000);
        Assert.Equal(StreamFitVerdict.DownscaleRecommended, a.Verdict);
        Assert.Equal(720, a.RecommendedHeightPx); // 720p30 ~ 3500 kbps <= 4000
        Assert.Equal(30, a.RecommendedFps);
    }

    [Fact]
    public void Budget_below_lowest_rung_is_too_low()
    {
        var a = StreamOutputDownscaleAdvisor.Advise(720, 30, StreamingPlatform.Generic, availableVideoKbps: 2000);
        Assert.Equal(StreamFitVerdict.TooLowForStreaming, a.Verdict);
        Assert.Equal(0, a.RecommendedHeightPx);
        Assert.Equal(0, a.RecommendedFps);
    }

    [Fact]
    public void Exactly_at_budget_is_sustainable()
    {
        var a = StreamOutputDownscaleAdvisor.Advise(720, 30, StreamingPlatform.Generic, availableVideoKbps: 3500);
        Assert.Equal(StreamFitVerdict.Sustainable, a.Verdict);
    }

    [Fact]
    public void A_downscale_is_always_below_the_target_bitrate()
    {
        var a = StreamOutputDownscaleAdvisor.Advise(1080, 60, StreamingPlatform.Twitch, availableVideoKbps: 20000);
        int recommended = StreamingBitrateAdvisor.BaselineKbps(a.RecommendedHeightPx, a.RecommendedFps);
        Assert.True(recommended <= a.BudgetKbps);
        Assert.True(recommended < a.TargetBaselineKbps);
    }

    [Fact]
    public void Never_promises_game_fps()
    {
        foreach (var platform in new[] { StreamingPlatform.Twitch, StreamingPlatform.YouTube, StreamingPlatform.Generic })
            foreach (var (h, f) in new[] { (1080, 60), (720, 30), (1440, 60) })
                foreach (var budget in new[] { 1500, 4000, 9000, 60000 })
                    Assert.False(FpsClaimDetector.ContainsClaim(
                        StreamOutputDownscaleAdvisor.Advise(h, f, platform, budget).Advice));
    }

    [Theory]
    [InlineData(0, 60, 5000)]
    [InlineData(1080, 0, 5000)]
    [InlineData(1080, 60, 0)]
    public void Invalid_arguments_throw(int h, int f, int budget)
        => Assert.Throws<ArgumentOutOfRangeException>(
            () => StreamOutputDownscaleAdvisor.Advise(h, f, StreamingPlatform.Generic, budget));
}
