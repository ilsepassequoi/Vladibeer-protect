using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MouseInputAdvisorTests
{
    [Theory]
    [InlineData(125)]
    [InlineData(249)]
    public void Low_rates_are_too_low_and_suggest_a_change(int hz)
    {
        var a = MouseInputAdvisor.Advise(hz);
        Assert.Equal(MousePollingVerdict.TooLow, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(250)]
    [InlineData(499)]
    public void Mid_rates_are_acceptable_without_a_pushed_change(int hz)
    {
        var a = MouseInputAdvisor.Advise(hz);
        Assert.Equal(MousePollingVerdict.Acceptable, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(500)]
    [InlineData(1000)]
    public void Good_band_is_inclusive_of_its_boundaries(int hz)
        => Assert.Equal(MousePollingVerdict.Good, MouseInputAdvisor.Advise(hz).Verdict);

    [Fact]
    public void Above_one_thousand_is_diminishing_returns()
        => Assert.Equal(MousePollingVerdict.DiminishingReturns, MouseInputAdvisor.Advise(1001).Verdict);

    [Fact]
    public void Never_promises_fps_and_frames_it_as_input_latency()
    {
        foreach (var hz in new[] { 125, 250, 500, 1000, 8000 })
        {
            var a = MouseInputAdvisor.Advise(hz);
            Assert.DoesNotMatch(@"\+?\s*\d+\s*%?\s*fps", a.Advice.ToLowerInvariant());
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-125)]
    public void Rejects_non_positive_rates(int hz)
        => Assert.Throws<ArgumentOutOfRangeException>(() => MouseInputAdvisor.Advise(hz));

    [Fact]
    public void Echoes_the_rate_in_the_result()
    {
        var a = MouseInputAdvisor.Advise(500);
        Assert.Equal(500, a.PollingHz);
    }
}
