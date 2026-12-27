using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class KeyboardActuationAdvisorTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void Non_hall_effect_has_nothing_to_tune(bool accidental, bool rapidTrigger)
    {
        var a = KeyboardActuationAdvisor.Advise(hallEffectKeyboard: false,
            accidentalPressesFromLowActuation: accidental, rapidTriggerEnabled: rapidTrigger);
        Assert.Equal(KeyboardActuationVerdict.NotHallEffectNothingToTune, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Accidental_presses_suggest_raising_actuation(bool rapidTrigger)
    {
        var a = KeyboardActuationAdvisor.Advise(hallEffectKeyboard: true,
            accidentalPressesFromLowActuation: true, rapidTriggerEnabled: rapidTrigger);
        Assert.Equal(KeyboardActuationVerdict.RaiseActuationPoint, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("arbitrage", a.Advice);
    }

    [Fact]
    public void No_issue_without_rapid_trigger_suggests_considering_it()
    {
        var a = KeyboardActuationAdvisor.Advise(hallEffectKeyboard: true,
            accidentalPressesFromLowActuation: false, rapidTriggerEnabled: false);
        Assert.Equal(KeyboardActuationVerdict.ConsiderRapidTrigger, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("AUTORISÉE", a.Advice);
    }

    [Fact]
    public void No_issue_with_rapid_trigger_is_well_tuned()
    {
        var a = KeyboardActuationAdvisor.Advise(hallEffectKeyboard: true,
            accidentalPressesFromLowActuation: false, rapidTriggerEnabled: true);
        Assert.Equal(KeyboardActuationVerdict.WellTunedFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var hall in new[] { true, false })
            foreach (var accidental in new[] { true, false })
                foreach (var rapid in new[] { true, false })
                {
                    var advice = KeyboardActuationAdvisor.Advise(hall, accidental, rapid).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
