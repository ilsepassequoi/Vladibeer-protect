using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class KeyboardPollingAdvisorTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Non_positive_is_unknown(int hz)
    {
        var a = KeyboardPollingAdvisor.Advise(hz);
        Assert.Equal(KeyboardPollingVerdict.Unknown, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(125)]
    public void Low_rate_suggests_a_modest_improvement(int hz)
    {
        var a = KeyboardPollingAdvisor.Advise(hz);
        Assert.Equal(KeyboardPollingVerdict.Low, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("modeste", a.Advice);
    }

    [Theory]
    [InlineData(250)]
    [InlineData(500)]
    [InlineData(1000)]
    public void Standard_rate_is_good(int hz)
    {
        var a = KeyboardPollingAdvisor.Advise(hz);
        Assert.Equal(KeyboardPollingVerdict.Standard, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(4000)]
    [InlineData(8000)]
    public void Very_high_rate_is_overhype(int hz)
    {
        var a = KeyboardPollingAdvisor.Advise(hz);
        Assert.Equal(KeyboardPollingVerdict.VeryHighOverhype, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("négligeable", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_representative_rates()
    {
        foreach (var hz in new[] { -1, 0, 100, 125, 250, 500, 1000, 2000, 4000, 8000 })
        {
            var advice = KeyboardPollingAdvisor.Advise(hz).Advice;
            Assert.False(string.IsNullOrWhiteSpace(advice));
            Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
        }
    }
}
