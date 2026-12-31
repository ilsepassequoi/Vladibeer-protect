using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MouseConnectionAdvisorTests
{
    [Fact]
    public void Wired_is_lowest_and_not_flagged()
    {
        foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.Mixed })
        {
            var a = MouseConnectionAdvisor.Advise(MouseConnection.Wired, scenario);
            Assert.Equal(MouseConnectionVerdict.WiredLowest, a.Verdict);
            Assert.False(a.ChangeSuggested);
        }
    }

    [Fact]
    public void Dongle_is_near_wired_and_not_flagged()
    {
        foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.Mixed })
        {
            var a = MouseConnectionAdvisor.Advise(MouseConnection.Dongle24Ghz, scenario);
            Assert.Equal(MouseConnectionVerdict.DongleNearWired, a.Verdict);
            Assert.False(a.ChangeSuggested);
        }
    }

    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Mixed)]
    public void Bluetooth_in_competitive_prefers_wired_or_dongle(UsageScenario scenario)
    {
        var a = MouseConnectionAdvisor.Advise(MouseConnection.Bluetooth, scenario);
        Assert.Equal(MouseConnectionVerdict.BluetoothCompetitivePreferWiredOrDongle, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Streaming)]
    public void Bluetooth_casual_is_fine(UsageScenario scenario)
    {
        var a = MouseConnectionAdvisor.Advise(MouseConnection.Bluetooth, scenario);
        Assert.Equal(MouseConnectionVerdict.BluetoothCasualFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Scenario_is_echoed_and_never_promises_fps()
    {
        foreach (var connection in new[] { MouseConnection.Wired, MouseConnection.Dongle24Ghz, MouseConnection.Bluetooth })
            foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.Mixed })
            {
                var a = MouseConnectionAdvisor.Advise(connection, scenario);
                Assert.Equal(scenario, a.Scenario);
                Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
            }
    }
}
