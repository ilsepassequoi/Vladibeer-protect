using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MinimumProcessorStateAdvisorTests
{
    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Out_of_range_is_unknown(int pct)
    {
        var a = MinimumProcessorStateAdvisor.Advise(pct);
        Assert.Equal(MinimumProcessorStateVerdict.Unknown, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(20)]
    public void Low_default_is_optimal(int pct)
    {
        var a = MinimumProcessorStateAdvisor.Advise(pct);
        Assert.Equal(MinimumProcessorStateVerdict.DefaultLowOptimal, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Equal(pct, a.MinimumPercent);
    }

    [Theory]
    [InlineData(21)]
    [InlineData(50)]
    [InlineData(99)]
    public void Elevated_but_not_pinned_suggests_lowering(int pct)
    {
        var a = MinimumProcessorStateAdvisor.Advise(pct);
        Assert.Equal(MinimumProcessorStateVerdict.ElevatedConsiderLowering, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Pinned_at_100_is_reconsider()
    {
        var a = MinimumProcessorStateAdvisor.Advise(100);
        Assert.Equal(MinimumProcessorStateVerdict.Pinned100Reconsider, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("trompeur", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_the_range()
    {
        for (int pct = -5; pct <= 105; pct++)
        {
            var advice = MinimumProcessorStateAdvisor.Advise(pct).Advice;
            Assert.False(string.IsNullOrWhiteSpace(advice));
            Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS ({pct}) : « {advice} »");
        }
    }
}
