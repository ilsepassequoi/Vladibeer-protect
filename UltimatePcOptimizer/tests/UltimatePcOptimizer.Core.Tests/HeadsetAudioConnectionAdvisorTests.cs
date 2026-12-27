using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class HeadsetAudioConnectionAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Wired_is_lowest_latency(bool mic)
    {
        var a = HeadsetAudioConnectionAdvisor.Advise(AudioConnectionType.Wired, micInUse: mic, scenario: UsageScenario.Competitive);
        Assert.Equal(HeadsetAudioConnectionVerdict.WiredLowestLatency, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Dongle_is_low_latency()
    {
        var a = HeadsetAudioConnectionAdvisor.Advise(AudioConnectionType.Wireless24Ghz, micInUse: true, scenario: UsageScenario.Competitive);
        Assert.Equal(HeadsetAudioConnectionVerdict.Wireless24GhzLowLatency, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Bluetooth_with_mic_flags_quality_collapse_in_any_scenario()
    {
        var a = HeadsetAudioConnectionAdvisor.Advise(AudioConnectionType.Bluetooth, micInUse: true, scenario: UsageScenario.General);
        Assert.Equal(HeadsetAudioConnectionVerdict.BluetoothMicCollapsesQuality, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Mixed)]
    public void Bluetooth_competitive_without_mic_prefers_wired_or_dongle(UsageScenario scenario)
    {
        var a = HeadsetAudioConnectionAdvisor.Advise(AudioConnectionType.Bluetooth, micInUse: false, scenario: scenario);
        Assert.Equal(HeadsetAudioConnectionVerdict.BluetoothCompetitivePreferWiredOrDongle, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Streaming)]
    public void Bluetooth_casual_without_mic_is_acceptable(UsageScenario scenario)
    {
        var a = HeadsetAudioConnectionAdvisor.Advise(AudioConnectionType.Bluetooth, micInUse: false, scenario: scenario);
        Assert.Equal(HeadsetAudioConnectionVerdict.BluetoothCasualAcceptable, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var conn in new[] { AudioConnectionType.Wired, AudioConnectionType.Wireless24Ghz, AudioConnectionType.Bluetooth })
            foreach (var mic in new[] { true, false })
                foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.Mixed })
                {
                    var advice = HeadsetAudioConnectionAdvisor.Advise(conn, mic, scenario).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
