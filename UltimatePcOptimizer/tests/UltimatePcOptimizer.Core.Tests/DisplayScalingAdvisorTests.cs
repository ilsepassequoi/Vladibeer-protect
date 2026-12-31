using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class DisplayScalingAdvisorTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-125)]
    public void Non_positive_scale_is_unknown(int scale)
    {
        var a = DisplayScalingAdvisor.Advise(scale);
        Assert.Equal(DisplayScalingVerdict.Unknown, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Hundred_percent_is_neutral()
    {
        var a = DisplayScalingAdvisor.Advise(100);
        Assert.Equal(DisplayScalingVerdict.AtHundredNeutral, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(125)]
    [InlineData(150)]
    [InlineData(200)]
    public void Above_hundred_has_no_fps_impact_no_change(int scale)
    {
        var a = DisplayScalingAdvisor.Advise(scale);
        Assert.Equal(DisplayScalingVerdict.AboveHundredReadabilityNoFpsImpact, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Below_hundred_is_an_unusual_preference()
    {
        var a = DisplayScalingAdvisor.Advise(75);
        Assert.Equal(DisplayScalingVerdict.BelowHundredUnusualPreference, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_suggests_a_change_for_performance()
    {
        foreach (var scale in new[] { 50, 75, 100, 125, 150, 175, 200, 250 })
            Assert.False(DisplayScalingAdvisor.Advise(scale).ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_a_range()
    {
        foreach (var scale in new[] { -1, 0, 50, 75, 100, 125, 150, 200, 300 })
        {
            var advice = DisplayScalingAdvisor.Advise(scale).Advice;
            Assert.False(string.IsNullOrWhiteSpace(advice));
            Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
        }
    }
}
