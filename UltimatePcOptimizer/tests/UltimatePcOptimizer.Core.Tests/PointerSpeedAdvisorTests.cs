using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class PointerSpeedAdvisorTests
{
    [Fact]
    public void Middle_value_is_one_to_one_and_needs_no_change()
    {
        var a = PointerSpeedAdvisor.Advise(10);
        Assert.Equal(PointerSpeedVerdict.OneToOne, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("1:1", a.Advice);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(9)]
    public void Below_middle_divides_movement(int value)
    {
        var a = PointerSpeedAdvisor.Advise(value);
        Assert.Equal(PointerSpeedVerdict.BelowDividing, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("DIVISE", a.Advice);
    }

    [Theory]
    [InlineData(11)]
    [InlineData(15)]
    [InlineData(20)]
    public void Above_middle_multiplies_movement(int value)
    {
        var a = PointerSpeedAdvisor.Advise(value);
        Assert.Equal(PointerSpeedVerdict.AboveMultiplying, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("MULTIPLIE", a.Advice);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(21)]
    [InlineData(100)]
    public void Out_of_range_is_flagged(int value)
    {
        var a = PointerSpeedAdvisor.Advise(value);
        Assert.Equal(PointerSpeedVerdict.OutOfRange, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_the_whole_range_and_beyond()
    {
        for (int value = -5; value <= 25; value++)
        {
            var advice = PointerSpeedAdvisor.Advise(value).Advice;
            Assert.False(string.IsNullOrWhiteSpace(advice));
            Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS ({value}) : « {advice} »");
        }
    }
}
