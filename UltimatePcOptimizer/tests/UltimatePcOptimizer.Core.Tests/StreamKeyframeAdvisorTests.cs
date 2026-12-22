using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class StreamKeyframeAdvisorTests
{
    [Fact]
    public void Two_seconds_is_ideal()
    {
        var a = StreamKeyframeAdvisor.Advise(2);
        Assert.Equal(KeyframeVerdict.Ideal, a.Verdict);
        Assert.Equal(2, a.RecommendedSeconds);
    }

    [Fact]
    public void Zero_means_auto_and_advises_an_explicit_value()
    {
        var a = StreamKeyframeAdvisor.Advise(0);
        Assert.Equal(KeyframeVerdict.Auto, a.Verdict);
        Assert.Contains("auto", a.Advice.ToLowerInvariant());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(4)]
    public void Near_values_are_acceptable(int seconds)
        => Assert.Equal(KeyframeVerdict.Acceptable, StreamKeyframeAdvisor.Advise(seconds).Verdict);

    [Theory]
    [InlineData(5)]
    [InlineData(10)]
    public void Above_the_reasonable_max_is_too_high(int seconds)
        => Assert.Equal(KeyframeVerdict.TooHigh, StreamKeyframeAdvisor.Advise(seconds).Verdict);

    [Fact]
    public void Boundary_at_max_reasonable_is_still_acceptable()
        => Assert.Equal(KeyframeVerdict.Acceptable,
            StreamKeyframeAdvisor.Advise(StreamKeyframeAdvisor.MaxReasonableSeconds).Verdict);

    [Fact]
    public void Negative_interval_throws()
        => Assert.Throws<ArgumentOutOfRangeException>(() => StreamKeyframeAdvisor.Advise(-1));

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(6)]
    public void Never_mentions_an_fps_number(int seconds)
        => Assert.DoesNotMatch(@"\+?\s*\d+\s*%?\s*fps", StreamKeyframeAdvisor.Advise(seconds).Advice.ToLowerInvariant());

    [Fact]
    public void Echoes_configured_value()
        => Assert.Equal(3, StreamKeyframeAdvisor.Advise(3).ConfiguredSeconds);
}
