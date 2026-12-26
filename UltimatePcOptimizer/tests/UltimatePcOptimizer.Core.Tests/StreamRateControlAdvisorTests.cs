using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class StreamRateControlAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Unknown_mode_is_unknown(bool live)
    {
        var a = StreamRateControlAdvisor.Advise(RateControlMode.Unknown, live);
        Assert.Equal(StreamRateControlVerdict.Unknown, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Cbr_on_live_is_correct_no_change()
    {
        var a = StreamRateControlAdvisor.Advise(RateControlMode.Cbr, liveStreaming: true);
        Assert.Equal(StreamRateControlVerdict.CbrCorrectForLive, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(RateControlMode.Vbr)]
    [InlineData(RateControlMode.Cqp)]
    public void Non_cbr_on_live_suggests_switching_to_cbr(RateControlMode mode)
    {
        var a = StreamRateControlAdvisor.Advise(mode, liveStreaming: true);
        Assert.Equal(StreamRateControlVerdict.NonCbrOnLiveSwitchToCbr, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("CBR", a.Advice);
    }

    [Theory]
    [InlineData(RateControlMode.Vbr)]
    [InlineData(RateControlMode.Cqp)]
    public void Variable_on_recording_is_good_no_change(RateControlMode mode)
    {
        var a = StreamRateControlAdvisor.Advise(mode, liveStreaming: false);
        Assert.Equal(StreamRateControlVerdict.VariableGoodForRecording, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Cbr_on_recording_is_optional_no_change()
    {
        var a = StreamRateControlAdvisor.Advise(RateControlMode.Cbr, liveStreaming: false);
        Assert.Equal(StreamRateControlVerdict.CbrOnRecordingOptional, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var mode in new[] { RateControlMode.Unknown, RateControlMode.Cbr, RateControlMode.Vbr,
                     RateControlMode.Cqp })
            foreach (var live in new[] { true, false })
            {
                var advice = StreamRateControlAdvisor.Advise(mode, live).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
