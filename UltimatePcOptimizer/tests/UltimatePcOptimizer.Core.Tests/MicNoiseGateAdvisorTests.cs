using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MicNoiseGateAdvisorTests
{
    [Fact]
    public void Gate_clipping_speech_lowers_threshold()
    {
        var a = MicNoiseGateAdvisor.Advise(gateEnabled: true, backgroundNoiseWhenIdle: false, gateClippingQuietSpeech: true);
        Assert.Equal(MicNoiseGateVerdict.LowerThresholdGateTooAggressive, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Clipping_takes_priority_over_bleed()
    {
        var a = MicNoiseGateAdvisor.Advise(gateEnabled: true, backgroundNoiseWhenIdle: true, gateClippingQuietSpeech: true);
        Assert.Equal(MicNoiseGateVerdict.LowerThresholdGateTooAggressive, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Gate_enabled_but_noise_bleeds_raises_threshold()
    {
        var a = MicNoiseGateAdvisor.Advise(gateEnabled: true, backgroundNoiseWhenIdle: true, gateClippingQuietSpeech: false);
        Assert.Equal(MicNoiseGateVerdict.RaiseThresholdNoiseBleeds, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Gate_well_set_is_kept()
    {
        var a = MicNoiseGateAdvisor.Advise(gateEnabled: true, backgroundNoiseWhenIdle: false, gateClippingQuietSpeech: false);
        Assert.Equal(MicNoiseGateVerdict.GateWellSet, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void No_gate_with_background_noise_suggests_one()
    {
        var a = MicNoiseGateAdvisor.Advise(gateEnabled: false, backgroundNoiseWhenIdle: true, gateClippingQuietSpeech: false);
        Assert.Equal(MicNoiseGateVerdict.ConsiderGateForBackgroundNoise, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void No_gate_quiet_environment_needs_none()
    {
        var a = MicNoiseGateAdvisor.Advise(gateEnabled: false, backgroundNoiseWhenIdle: false, gateClippingQuietSpeech: false);
        Assert.Equal(MicNoiseGateVerdict.NoGateNeeded, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Clipping_flag_ignored_when_gate_disabled()
    {
        // No gate means it cannot be clipping speech; the background-noise axis decides.
        var a = MicNoiseGateAdvisor.Advise(gateEnabled: false, backgroundNoiseWhenIdle: false, gateClippingQuietSpeech: true);
        Assert.Equal(MicNoiseGateVerdict.NoGateNeeded, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Change_matches_expected_and_never_promises_fps()
    {
        foreach (var enabled in new[] { true, false })
            foreach (var bleed in new[] { true, false })
                foreach (var clip in new[] { true, false })
                {
                    var a = MicNoiseGateAdvisor.Advise(enabled, bleed, clip);
                    bool expectChange = enabled ? (clip || bleed) : bleed;
                    Assert.Equal(expectChange, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
