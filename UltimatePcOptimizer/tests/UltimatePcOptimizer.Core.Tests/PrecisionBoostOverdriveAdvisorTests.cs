using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class PrecisionBoostOverdriveAdvisorTests
{
    [Fact]
    public void Unvalidated_curve_optimizer_is_flagged()
    {
        var a = PrecisionBoostOverdriveAdvisor.Advise(PboState.EnabledWithCurveOptimizer, adequateCooling: true, stabilityValidated: false);
        Assert.Equal(PboVerdict.BackOffUnvalidatedCurveOptimizer, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Unvalidated_curve_optimizer_flagged_regardless_of_cooling()
    {
        var a = PrecisionBoostOverdriveAdvisor.Advise(PboState.EnabledWithCurveOptimizer, adequateCooling: false, stabilityValidated: false);
        Assert.Equal(PboVerdict.BackOffUnvalidatedCurveOptimizer, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Validated_curve_optimizer_with_cooling_is_fine()
    {
        var a = PrecisionBoostOverdriveAdvisor.Advise(PboState.EnabledWithCurveOptimizer, adequateCooling: true, stabilityValidated: true);
        Assert.Equal(PboVerdict.ValidatedCurveOptimizerFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Validated_curve_optimizer_cooling_limited()
    {
        var a = PrecisionBoostOverdriveAdvisor.Advise(PboState.EnabledWithCurveOptimizer, adequateCooling: false, stabilityValidated: true);
        Assert.Equal(PboVerdict.CurveOptimizerValidatedButCoolingLimited, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Stock_pbo_with_cooling_optional_curve_optimizer()
    {
        var a = PrecisionBoostOverdriveAdvisor.Advise(PboState.EnabledStock, adequateCooling: true, stabilityValidated: false);
        Assert.Equal(PboVerdict.StockPboOptionalCurveOptimizer, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Stock_pbo_cooling_limited()
    {
        var a = PrecisionBoostOverdriveAdvisor.Advise(PboState.EnabledStock, adequateCooling: false, stabilityValidated: false);
        Assert.Equal(PboVerdict.PboCoolingLimited, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Disabled_with_cooling_is_optional_enable()
    {
        var a = PrecisionBoostOverdriveAdvisor.Advise(PboState.Disabled, adequateCooling: true, stabilityValidated: false);
        Assert.Equal(PboVerdict.DisabledOptionalEnableWithCooling, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Disabled_cooling_limited_keep_stock()
    {
        var a = PrecisionBoostOverdriveAdvisor.Advise(PboState.Disabled, adequateCooling: false, stabilityValidated: false);
        Assert.Equal(PboVerdict.DisabledKeepCoolingLimited, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Unknown_gives_no_advice()
    {
        var a = PrecisionBoostOverdriveAdvisor.Advise(PboState.Unknown, adequateCooling: true, stabilityValidated: true);
        Assert.Equal(PboVerdict.UnknownCannotJudge, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Only_unvalidated_curve_optimizer_suggests_change_and_never_promises_fps()
    {
        foreach (PboState state in System.Enum.GetValues(typeof(PboState)))
            foreach (var cooling in new[] { true, false })
                foreach (var validated in new[] { true, false })
                {
                    var a = PrecisionBoostOverdriveAdvisor.Advise(state, cooling, validated);
                    bool expectChange = state == PboState.EnabledWithCurveOptimizer && !validated;
                    Assert.Equal(expectChange, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
