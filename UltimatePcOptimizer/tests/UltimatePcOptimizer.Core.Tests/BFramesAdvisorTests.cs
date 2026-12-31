using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class BFramesAdvisorTests
{
    [Fact]
    public void Negative_is_unknown()
    {
        var a = BFramesAdvisor.Advise(-1, liveStreaming: true);
        Assert.Equal(BFramesVerdict.Unknown, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Zero_is_low_latency_ok_no_change()
    {
        var a = BFramesAdvisor.Advise(0, liveStreaming: true);
        Assert.Equal(BFramesVerdict.ZeroLowLatencyOkConsiderTwo, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public void One_to_four_is_a_good_balance_no_change(int b)
    {
        var a = BFramesAdvisor.Advise(b, liveStreaming: true);
        Assert.Equal(BFramesVerdict.ModerateGoodBalance, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(8)]
    public void High_in_live_suggests_reducing(int b)
    {
        var a = BFramesAdvisor.Advise(b, liveStreaming: true);
        Assert.Equal(BFramesVerdict.HighForLiveReduce, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(8)]
    public void High_in_recording_is_acceptable_no_change(int b)
    {
        var a = BFramesAdvisor.Advise(b, liveStreaming: false);
        Assert.Equal(BFramesVerdict.HighForRecordingAcceptable, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Threshold_boundary_four_is_moderate_five_is_high()
    {
        Assert.Equal(BFramesVerdict.ModerateGoodBalance, BFramesAdvisor.Advise(4, true).Verdict);
        Assert.Equal(BFramesVerdict.HighForLiveReduce, BFramesAdvisor.Advise(5, true).Verdict);
    }

    [Fact]
    public void Never_promises_fps_across_a_sweep()
    {
        foreach (var b in new[] { -1, 0, 1, 2, 3, 4, 5, 8, 16 })
            foreach (var live in new[] { true, false })
            {
                var advice = BFramesAdvisor.Advise(b, live).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
