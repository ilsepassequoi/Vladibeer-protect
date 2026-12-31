using System;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class WifiLinkAdvisorTests
{
    [Theory]
    [InlineData(-45, WifiSignalVerdict.Strong)]
    [InlineData(-60, WifiSignalVerdict.Strong)]   // borne haute
    [InlineData(-63, WifiSignalVerdict.Adequate)]
    [InlineData(-67, WifiSignalVerdict.Adequate)] // borne
    [InlineData(-70, WifiSignalVerdict.Weak)]
    [InlineData(-75, WifiSignalVerdict.Weak)]     // borne
    [InlineData(-82, WifiSignalVerdict.VeryWeak)]
    public void Classifies_signal_strength(int rssi, WifiSignalVerdict expected)
        => Assert.Equal(expected, WifiLinkAdvisor.Advise(rssi, WifiBand.FiveGhz, UsageScenario.General).Verdict);

    [Fact]
    public void Weak_signal_recommends_a_change()
    {
        var advice = WifiLinkAdvisor.Advise(-78, WifiBand.FiveGhz, UsageScenario.General);
        Assert.True(advice.ChangeRecommended);
        Assert.Contains("très faible", advice.Advice);
    }

    [Fact]
    public void Strong_signal_on_5ghz_general_needs_no_change()
    {
        var advice = WifiLinkAdvisor.Advise(-50, WifiBand.FiveGhz, UsageScenario.General);
        Assert.False(advice.ChangeRecommended);
    }

    [Fact]
    public void Competitive_on_2_4ghz_recommends_switching_band_even_with_good_signal()
    {
        var advice = WifiLinkAdvisor.Advise(-55, WifiBand.TwoPointFourGhz, UsageScenario.Competitive);
        Assert.True(advice.ChangeRecommended);
        Assert.Contains("5 GHz", advice.Advice);
    }

    [Fact]
    public void Demanding_scenarios_mention_wired_option()
    {
        var advice = WifiLinkAdvisor.Advise(-55, WifiBand.FiveGhz, UsageScenario.Streaming);
        Assert.Contains("filaire", advice.Advice);
    }

    [Fact]
    public void Never_promises_fps()
    {
        foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.Mixed })
            foreach (var band in new[] { WifiBand.TwoPointFourGhz, WifiBand.FiveGhz, WifiBand.SixGhz, WifiBand.Unknown })
                foreach (var rssi in new[] { -40, -63, -72, -88 })
                    Assert.False(FpsClaimDetector.ContainsClaim(WifiLinkAdvisor.Advise(rssi, band, scenario).Advice));
    }

    [Theory]
    [InlineData(5)]
    [InlineData(-101)]
    public void Invalid_rssi_throws(int rssi)
        => Assert.Throws<ArgumentOutOfRangeException>(
            () => WifiLinkAdvisor.Advise(rssi, WifiBand.FiveGhz, UsageScenario.General));
}
