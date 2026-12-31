using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ControllerConnectionAdvisorTests
{
    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Streaming)]
    [InlineData(UsageScenario.Mixed)]
    public void Wired_is_lowest_latency_no_change(UsageScenario scenario)
    {
        var a = ControllerConnectionAdvisor.Advise(ControllerConnection.Wired, scenario);
        Assert.Equal(ControllerConnectionVerdict.WiredLowest, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Competitive)]
    public void Dongle_is_near_wired_no_change(UsageScenario scenario)
    {
        var a = ControllerConnectionAdvisor.Advise(ControllerConnection.Dongle24Ghz, scenario);
        Assert.Equal(ControllerConnectionVerdict.DongleNearWired, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Mixed)]
    public void Bluetooth_in_competitive_prefers_wired_or_dongle(UsageScenario scenario)
    {
        var a = ControllerConnectionAdvisor.Advise(ControllerConnection.Bluetooth, scenario);
        Assert.Equal(ControllerConnectionVerdict.BluetoothCompetitivePreferWiredOrDongle, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Streaming)]
    public void Bluetooth_outside_competitive_is_fine(UsageScenario scenario)
    {
        var a = ControllerConnectionAdvisor.Advise(ControllerConnection.Bluetooth, scenario);
        Assert.Equal(ControllerConnectionVerdict.BluetoothCasualFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Scenario_is_echoed_back()
    {
        var a = ControllerConnectionAdvisor.Advise(ControllerConnection.Wired, UsageScenario.Streaming);
        Assert.Equal(UsageScenario.Streaming, a.Scenario);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var connection in new[] { ControllerConnection.Wired, ControllerConnection.Dongle24Ghz,
                     ControllerConnection.Bluetooth })
            foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive,
                         UsageScenario.Streaming, UsageScenario.Mixed })
            {
                var advice = ControllerConnectionAdvisor.Advise(connection, scenario).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
