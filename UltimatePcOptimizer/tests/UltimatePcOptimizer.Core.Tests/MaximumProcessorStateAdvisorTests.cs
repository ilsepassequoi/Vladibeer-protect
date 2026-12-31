using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MaximumProcessorStateAdvisorTests
{
    [Theory]
    [InlineData(-1, false)]
    [InlineData(101, true)]
    public void Out_of_range_is_unknown(int pct, bool battery)
    {
        var a = MaximumProcessorStateAdvisor.Advise(pct, battery);
        Assert.Equal(MaximumProcessorStateVerdict.Unknown, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Full_hundred_is_optimal_regardless_of_source(bool battery)
    {
        var a = MaximumProcessorStateAdvisor.Advise(100, battery);
        Assert.Equal(MaximumProcessorStateVerdict.Full100Optimal, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Equal(100, a.MaximumPercent);
    }

    [Theory]
    [InlineData(99)]
    [InlineData(50)]
    [InlineData(0)]
    public void Reduced_on_battery_is_a_tradeoff(int pct)
    {
        var a = MaximumProcessorStateAdvisor.Advise(pct, onBattery: true);
        Assert.Equal(MaximumProcessorStateVerdict.ReducedOnBatteryTradeoff, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(99)]
    [InlineData(80)]
    public void Reduced_on_ac_suggests_raising(int pct)
    {
        var a = MaximumProcessorStateAdvisor.Advise(pct, onBattery: false);
        Assert.Equal(MaximumProcessorStateVerdict.ReducedOnAcRaiseForPerformance, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("secteur", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_the_range()
    {
        foreach (var battery in new[] { true, false })
            for (int pct = -5; pct <= 105; pct++)
            {
                var advice = MaximumProcessorStateAdvisor.Advise(pct, battery).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS ({pct}, {battery}) : « {advice} »");
            }
    }
}
