using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class NetworkLinkAdvisorTests
{
    [Fact]
    public void Gigabit_full_duplex_is_good()
    {
        var a = NetworkLinkAdvisor.Advise(1000, fullDuplex: true);
        Assert.Equal(NetworkLinkVerdict.Good, a.Verdict);
        Assert.True(a.FullDuplex);
        Assert.Equal(1000, a.LinkSpeedMbps);
    }

    [Fact]
    public void Faster_than_gigabit_is_good()
        => Assert.Equal(NetworkLinkVerdict.Good, NetworkLinkAdvisor.Advise(2500, true).Verdict);

    [Fact]
    public void Fast_ethernet_full_duplex_is_acceptable()
        => Assert.Equal(NetworkLinkVerdict.Acceptable, NetworkLinkAdvisor.Advise(100, true).Verdict);

    [Fact]
    public void Just_below_gigabit_is_acceptable()
        => Assert.Equal(NetworkLinkVerdict.Acceptable, NetworkLinkAdvisor.Advise(999, true).Verdict);

    [Fact]
    public void Ten_megabit_full_duplex_is_low_speed()
        => Assert.Equal(NetworkLinkVerdict.LowSpeed, NetworkLinkAdvisor.Advise(10, true).Verdict);

    [Theory]
    [InlineData(10)]
    [InlineData(100)]
    [InlineData(1000)]
    public void Half_duplex_is_always_a_problem_regardless_of_speed(int mbps)
    {
        var a = NetworkLinkAdvisor.Advise(mbps, fullDuplex: false);
        Assert.Equal(NetworkLinkVerdict.HalfDuplexProblem, a.Verdict);
        Assert.False(a.FullDuplex);
    }

    [Theory]
    [InlineData(10, true)]
    [InlineData(100, false)]
    [InlineData(1000, true)]
    public void Never_promises_fps(int mbps, bool duplex)
        => Assert.DoesNotMatch(@"\+?\s*\d+\s*%?\s*fps", NetworkLinkAdvisor.Advise(mbps, duplex).Advice.ToLowerInvariant());

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    public void Non_positive_speed_throws(int mbps)
        => Assert.Throws<ArgumentOutOfRangeException>(() => NetworkLinkAdvisor.Advise(mbps, true));

    [Fact]
    public void Half_duplex_advice_points_at_cable_and_adapter_setting()
    {
        var a = NetworkLinkAdvisor.Advise(100, false);
        Assert.Contains("semi-duplex", a.Advice);
        Assert.Contains("câble", a.Advice);
    }
}
