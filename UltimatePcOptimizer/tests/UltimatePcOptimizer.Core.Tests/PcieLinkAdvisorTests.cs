using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class PcieLinkAdvisorTests
{
    [Theory]
    [InlineData(0, 16)]
    [InlineData(4, 0)]
    [InlineData(-1, -1)]
    public void Invalid_values_are_unknown(int gen, int lanes)
    {
        var a = PcieLinkAdvisor.Advise(gen, lanes);
        Assert.Equal(PcieLinkVerdict.Unknown, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(3, 16)]
    [InlineData(4, 16)]
    [InlineData(5, 16)]
    public void Full_link_is_healthy_no_change(int gen, int lanes)
    {
        var a = PcieLinkAdvisor.Advise(gen, lanes);
        Assert.Equal(PcieLinkVerdict.HealthyFullLink, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(3, 8)]
    [InlineData(4, 8)]
    public void Eight_lanes_modern_is_negligible_no_change(int gen, int lanes)
    {
        var a = PcieLinkAdvisor.Advise(gen, lanes);
        Assert.Equal(PcieLinkVerdict.EightLanesNegligible, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(3, 4)]
    [InlineData(1, 16)]
    [InlineData(2, 16)]
    [InlineData(2, 8)]
    public void Narrow_or_slow_link_suggests_checking_seating(int gen, int lanes)
    {
        var a = PcieLinkAdvisor.Advise(gen, lanes);
        Assert.Equal(PcieLinkVerdict.DegradedCheckSeating, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Degraded_advice_includes_the_native_x4_caveat()
    {
        var a = PcieLinkAdvisor.Advise(3, 4);
        Assert.Contains("nativement", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_a_sweep()
    {
        foreach (var gen in new[] { -1, 0, 1, 2, 3, 4, 5 })
            foreach (var lanes in new[] { -1, 0, 1, 4, 8, 16 })
            {
                var advice = PcieLinkAdvisor.Advise(gen, lanes).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
