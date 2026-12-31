using System.Linq;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class InputLatencyReportTests
{
    private static MouseInputAdvice Mouse(MousePollingVerdict v) => new(v, 500, false, "x");
    private static PointerPrecisionAdvice Ptr(PointerPrecisionVerdict v) => new(v, false, "x");

    [Fact]
    public void Good_polling_and_accel_off_is_ready_with_no_actions()
    {
        var s = InputLatencyReport.Evaluate(Mouse(MousePollingVerdict.Good), Ptr(PointerPrecisionVerdict.AlreadyDisabled));
        Assert.Equal(InputReadiness.Ready, s.Overall);
        Assert.Empty(s.Actions);
    }

    [Fact]
    public void Diminishing_returns_polling_is_still_ready()
        => Assert.Equal(InputReadiness.Ready,
            InputLatencyReport.Evaluate(Mouse(MousePollingVerdict.DiminishingReturns),
                Ptr(PointerPrecisionVerdict.AlreadyDisabled)).Overall);

    [Fact]
    public void Optional_preference_accel_is_not_an_action()
        => Assert.Equal(InputReadiness.Ready,
            InputLatencyReport.Evaluate(Mouse(MousePollingVerdict.Good),
                Ptr(PointerPrecisionVerdict.OptionalPreference)).Overall);

    [Fact]
    public void Low_polling_needs_attention()
    {
        var s = InputLatencyReport.Evaluate(Mouse(MousePollingVerdict.TooLow), Ptr(PointerPrecisionVerdict.AlreadyDisabled));
        Assert.Equal(InputReadiness.NeedsAttention, s.Overall);
        Assert.Contains("scrutation", s.Actions.Single());
    }

    [Fact]
    public void Accel_on_for_competitive_needs_attention()
    {
        var s = InputLatencyReport.Evaluate(Mouse(MousePollingVerdict.Good), Ptr(PointerPrecisionVerdict.DisableRecommended));
        Assert.Equal(InputReadiness.NeedsAttention, s.Overall);
        Assert.Contains("pointeur", s.Actions.Single());
    }

    [Fact]
    public void Acceptable_polling_alone_is_a_minor_tweak()
    {
        var s = InputLatencyReport.Evaluate(Mouse(MousePollingVerdict.Acceptable), Ptr(PointerPrecisionVerdict.AlreadyDisabled));
        Assert.Equal(InputReadiness.MinorTweaks, s.Overall);
        Assert.Contains("Optionnel", s.Actions.Single());
        Assert.Contains("optionnel", s.Summary);
    }

    [Fact]
    public void Two_problems_list_both_with_accel_first()
    {
        var s = InputLatencyReport.Evaluate(Mouse(MousePollingVerdict.TooLow), Ptr(PointerPrecisionVerdict.DisableRecommended));
        Assert.Equal(InputReadiness.NeedsAttention, s.Overall);
        Assert.Equal(2, s.Actions.Count);
        Assert.Contains("pointeur", s.Actions[0]);
        Assert.Contains("scrutation", s.Actions[1]);
        Assert.Contains("+ 1 autre", s.Summary);
    }

    [Fact]
    public void Passes_through_each_verdict()
    {
        var s = InputLatencyReport.Evaluate(Mouse(MousePollingVerdict.Acceptable), Ptr(PointerPrecisionVerdict.DisableRecommended));
        Assert.Equal(MousePollingVerdict.Acceptable, s.Polling);
        Assert.Equal(PointerPrecisionVerdict.DisableRecommended, s.Pointer);
    }

    [Theory]
    [InlineData(MousePollingVerdict.TooLow, PointerPrecisionVerdict.DisableRecommended)]
    [InlineData(MousePollingVerdict.Acceptable, PointerPrecisionVerdict.AlreadyDisabled)]
    [InlineData(MousePollingVerdict.Good, PointerPrecisionVerdict.OptionalPreference)]
    public void Never_promises_fps(MousePollingVerdict m, PointerPrecisionVerdict p)
    {
        var s = InputLatencyReport.Evaluate(Mouse(m), Ptr(p));
        Assert.False(FpsClaimDetector.ContainsClaim(s.Summary), s.Summary);
        foreach (var action in s.Actions)
            Assert.False(FpsClaimDetector.ContainsClaim(action), action);
    }

    [Fact]
    public void Null_arguments_throw()
        => Assert.Throws<ArgumentNullException>(() =>
            InputLatencyReport.Evaluate(null!, Ptr(PointerPrecisionVerdict.AlreadyDisabled)));
}
