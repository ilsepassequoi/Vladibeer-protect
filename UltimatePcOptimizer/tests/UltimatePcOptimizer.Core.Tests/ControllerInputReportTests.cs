using System;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ControllerInputReportTests
{
    // Wired => WiredLowest (not flagged); Bluetooth + competitive => prefer wired (flagged).
    private static ControllerConnectionAdvice ConnectionOk() =>
        ControllerConnectionAdvisor.Advise(ControllerConnection.Wired, UsageScenario.Competitive);
    private static ControllerConnectionAdvice ConnectionFlagged() =>
        ControllerConnectionAdvisor.Advise(ControllerConnection.Bluetooth, UsageScenario.Competitive);

    // No symptom => balanced (not flagged); drift observed => drift (flagged).
    private static ControllerDeadzoneAdvice DeadzoneOk() =>
        ControllerDeadzoneAdvisor.Advise(driftObserved: false, sluggishNearCenter: false);
    private static ControllerDeadzoneAdvice DeadzoneFlagged() =>
        ControllerDeadzoneAdvisor.Advise(driftObserved: true, sluggishNearCenter: false);

    // Disabled + native fine => leave disabled (not flagged); enabled + native + no remap => redundant (flagged).
    private static SteamInputAdvice SteamInputOk() =>
        SteamInputAdvisor.Advise(steamInputEnabled: false, controllerWorksNatively: true, needsRemappingOrCompat: false);
    private static SteamInputAdvice SteamInputFlagged() =>
        SteamInputAdvisor.Advise(steamInputEnabled: true, controllerWorksNatively: true, needsRemappingOrCompat: false);

    [Fact]
    public void Helpers_have_expected_change_flags()
    {
        Assert.False(ConnectionOk().ChangeSuggested);
        Assert.True(ConnectionFlagged().ChangeSuggested);
        Assert.False(DeadzoneOk().ChangeSuggested);
        Assert.True(DeadzoneFlagged().ChangeSuggested);
        Assert.False(SteamInputOk().ChangeSuggested);
        Assert.True(SteamInputFlagged().ChangeSuggested);
    }

    [Fact]
    public void Ready_when_nothing_flagged()
    {
        var r = ControllerInputReport.Evaluate(ConnectionOk(), DeadzoneOk(), SteamInputOk());
        Assert.Equal(ControllerInputReadiness.InputChainReady, r.Readiness);
        Assert.Equal(0, r.FlaggedSettingCount);
    }

    [Fact]
    public void Connection_has_highest_priority()
    {
        var connection = ConnectionFlagged();
        var r = ControllerInputReport.Evaluate(connection, DeadzoneFlagged(), SteamInputFlagged());
        Assert.Equal(ControllerInputReadiness.SettingsToAdjust, r.Readiness);
        Assert.Equal(3, r.FlaggedSettingCount);
        Assert.Equal(connection.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Deadzone_used_when_connection_ok()
    {
        var deadzone = DeadzoneFlagged();
        var r = ControllerInputReport.Evaluate(ConnectionOk(), deadzone, SteamInputFlagged());
        Assert.Equal(2, r.FlaggedSettingCount);
        Assert.Equal(deadzone.Advice, r.PrimaryStep);
    }

    [Fact]
    public void SteamInput_used_when_connection_and_deadzone_ok()
    {
        var steamInput = SteamInputFlagged();
        var r = ControllerInputReport.Evaluate(ConnectionOk(), DeadzoneOk(), steamInput);
        Assert.Equal(1, r.FlaggedSettingCount);
        Assert.Equal(steamInput.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Null_arguments_are_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => ControllerInputReport.Evaluate(null!, DeadzoneOk(), SteamInputOk()));
        Assert.Throws<ArgumentNullException>(() => ControllerInputReport.Evaluate(ConnectionOk(), null!, SteamInputOk()));
        Assert.Throws<ArgumentNullException>(() => ControllerInputReport.Evaluate(ConnectionOk(), DeadzoneOk(), null!));
    }

    [Fact]
    public void Never_promises_fps_on_step_or_summary()
    {
        var conns = new[] { ConnectionOk(), ConnectionFlagged() };
        var dzs = new[] { DeadzoneOk(), DeadzoneFlagged() };
        var sis = new[] { SteamInputOk(), SteamInputFlagged() };
        foreach (var c in conns)
            foreach (var d in dzs)
                foreach (var si in sis)
                {
                    var r = ControllerInputReport.Evaluate(c, d, si);
                    Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep), $"Étape : « {r.PrimaryStep} »");
                    Assert.False(FpsClaimDetector.ContainsClaim(r.Summary), $"Résumé : « {r.Summary} »");
                }
    }
}
