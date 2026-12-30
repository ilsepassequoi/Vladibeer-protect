using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class KeyboardInputReportTests
{
    // Polling 1000 Hz => Standard (not flagged); 125 Hz => Low (flagged).
    private static KeyboardPollingAdvice PollingOk() => KeyboardPollingAdvisor.Advise(1000);
    private static KeyboardPollingAdvice PollingFlagged() => KeyboardPollingAdvisor.Advise(125);

    // NKRO enabled => optimal (not flagged); NKRO available but off => enable (flagged).
    private static KeyboardRolloverAdvice RolloverOk() =>
        KeyboardRolloverAdvisor.Advise(KeyboardRolloverCapability.Nkro, antiGhostingEnabled: true, ghostingObserved: false);
    private static KeyboardRolloverAdvice RolloverFlagged() =>
        KeyboardRolloverAdvisor.Advise(KeyboardRolloverCapability.Nkro, antiGhostingEnabled: false, ghostingObserved: false);

    // Hall-effect, no accidental presses, rapid trigger on => well set (not flagged);
    // Hall-effect with accidental presses => raise actuation (flagged).
    private static KeyboardActuationAdvice ActuationOk() =>
        KeyboardActuationAdvisor.Advise(hallEffectKeyboard: true, accidentalPressesFromLowActuation: false, rapidTriggerEnabled: true);
    private static KeyboardActuationAdvice ActuationFlagged() =>
        KeyboardActuationAdvisor.Advise(hallEffectKeyboard: true, accidentalPressesFromLowActuation: true, rapidTriggerEnabled: false);

    [Fact]
    public void Helpers_have_expected_change_flags()
    {
        Assert.False(PollingOk().ChangeSuggested);
        Assert.True(PollingFlagged().ChangeSuggested);
        Assert.False(RolloverOk().ChangeSuggested);
        Assert.True(RolloverFlagged().ChangeSuggested);
        Assert.False(ActuationOk().ChangeSuggested);
        Assert.True(ActuationFlagged().ChangeSuggested);
    }

    [Fact]
    public void Ready_when_nothing_flagged()
    {
        var r = KeyboardInputReport.Evaluate(PollingOk(), RolloverOk(), ActuationOk());
        Assert.Equal(KeyboardInputReadiness.InputChainReady, r.Readiness);
        Assert.Equal(0, r.FlaggedSettingCount);
    }

    [Fact]
    public void Polling_has_highest_priority()
    {
        var polling = PollingFlagged();
        var r = KeyboardInputReport.Evaluate(polling, RolloverFlagged(), ActuationFlagged());
        Assert.Equal(KeyboardInputReadiness.SettingsToAdjust, r.Readiness);
        Assert.Equal(3, r.FlaggedSettingCount);
        Assert.Equal(polling.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Rollover_used_when_polling_ok()
    {
        var rollover = RolloverFlagged();
        var r = KeyboardInputReport.Evaluate(PollingOk(), rollover, ActuationFlagged());
        Assert.Equal(2, r.FlaggedSettingCount);
        Assert.Equal(rollover.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Actuation_used_when_polling_and_rollover_ok()
    {
        var actuation = ActuationFlagged();
        var r = KeyboardInputReport.Evaluate(PollingOk(), RolloverOk(), actuation);
        Assert.Equal(1, r.FlaggedSettingCount);
        Assert.Equal(actuation.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Null_arguments_are_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => KeyboardInputReport.Evaluate(null!, RolloverOk(), ActuationOk()));
        Assert.Throws<ArgumentNullException>(() => KeyboardInputReport.Evaluate(PollingOk(), null!, ActuationOk()));
        Assert.Throws<ArgumentNullException>(() => KeyboardInputReport.Evaluate(PollingOk(), RolloverOk(), null!));
    }

    [Fact]
    public void Never_promises_fps_on_step_or_summary()
    {
        var polls = new[] { PollingOk(), PollingFlagged() };
        var rolls = new[] { RolloverOk(), RolloverFlagged() };
        var acts = new[] { ActuationOk(), ActuationFlagged() };
        foreach (var p in polls)
            foreach (var ro in rolls)
                foreach (var ac in acts)
                {
                    var r = KeyboardInputReport.Evaluate(p, ro, ac);
                    Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep), $"Étape : « {r.PrimaryStep} »");
                    Assert.False(FpsClaimDetector.ContainsClaim(r.Summary), $"Résumé : « {r.Summary} »");
                }
    }
}
