using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class KeyboardConnectionAdvisorTests
{
    [Fact]
    public void Wired_is_lowest_and_not_flagged()
    {
        foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.Mixed })
        {
            var a = KeyboardConnectionAdvisor.Advise(KeyboardConnection.Wired, scenario);
            Assert.Equal(KeyboardConnectionVerdict.WiredLowest, a.Verdict);
            Assert.False(a.ChangeSuggested);
        }
    }

    [Fact]
    public void Dongle_is_near_wired_and_not_flagged()
    {
        foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.Mixed })
        {
            var a = KeyboardConnectionAdvisor.Advise(KeyboardConnection.Dongle24Ghz, scenario);
            Assert.Equal(KeyboardConnectionVerdict.DongleNearWired, a.Verdict);
            Assert.False(a.ChangeSuggested);
        }
    }

    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Mixed)]
    public void Bluetooth_in_competitive_prefers_wired_or_dongle(UsageScenario scenario)
    {
        var a = KeyboardConnectionAdvisor.Advise(KeyboardConnection.Bluetooth, scenario);
        Assert.Equal(KeyboardConnectionVerdict.BluetoothCompetitivePreferWiredOrDongle, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Streaming)]
    public void Bluetooth_casual_is_fine(UsageScenario scenario)
    {
        var a = KeyboardConnectionAdvisor.Advise(KeyboardConnection.Bluetooth, scenario);
        Assert.Equal(KeyboardConnectionVerdict.BluetoothCasualFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Scenario_is_echoed_and_never_promises_fps()
    {
        foreach (var connection in new[] { KeyboardConnection.Wired, KeyboardConnection.Dongle24Ghz, KeyboardConnection.Bluetooth })
            foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.Mixed })
            {
                var a = KeyboardConnectionAdvisor.Advise(connection, scenario);
                Assert.Equal(scenario, a.Scenario);
                Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
            }
    }
}
