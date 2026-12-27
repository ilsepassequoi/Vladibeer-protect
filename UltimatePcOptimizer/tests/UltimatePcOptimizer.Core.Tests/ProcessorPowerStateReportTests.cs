using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ProcessorPowerStateReportTests
{
    private static MinimumProcessorStateAdvice MinLow() => MinimumProcessorStateAdvisor.Advise(5);
    private static MinimumProcessorStateAdvice MinPinned() => MinimumProcessorStateAdvisor.Advise(100);
    private static MinimumProcessorStateAdvice MinUnknown() => MinimumProcessorStateAdvisor.Advise(-1);

    private static MaximumProcessorStateAdvice MaxFull() => MaximumProcessorStateAdvisor.Advise(100, onBattery: false);
    private static MaximumProcessorStateAdvice MaxReducedAc() => MaximumProcessorStateAdvisor.Advise(80, onBattery: false);

    [Fact]
    public void Both_correct_is_correct_and_anchors_on_ceiling()
    {
        var max = MaxFull();
        var r = ProcessorPowerStateReport.Evaluate(MinLow(), max);
        Assert.Equal(ProcessorPowerStateReadiness.Correct, r.Readiness);
        Assert.Equal(max.Advice, r.PrimaryStep);
        Assert.Contains("correcte", r.Summary);
    }

    [Fact]
    public void Reduced_ceiling_on_ac_surfaces_ceiling_step()
    {
        var max = MaxReducedAc();
        var r = ProcessorPowerStateReport.Evaluate(MinLow(), max);
        Assert.Equal(ProcessorPowerStateReadiness.ActionWouldImprove, r.Readiness);
        Assert.Equal(max.Advice, r.PrimaryStep);
        Assert.Contains("remonter le plafond", r.Summary);
    }

    [Fact]
    public void Pinned_floor_surfaces_floor_step()
    {
        var min = MinPinned();
        var r = ProcessorPowerStateReport.Evaluate(min, MaxFull());
        Assert.Equal(ProcessorPowerStateReadiness.ActionWouldImprove, r.Readiness);
        Assert.Equal(min.Advice, r.PrimaryStep);
        Assert.Contains("abaisser le plancher", r.Summary);
    }

    [Fact]
    public void Both_actions_prioritise_the_ceiling()
    {
        var max = MaxReducedAc();
        var r = ProcessorPowerStateReport.Evaluate(MinPinned(), max);
        Assert.Equal(ProcessorPowerStateReadiness.ActionWouldImprove, r.Readiness);
        Assert.Equal(max.Advice, r.PrimaryStep);
        Assert.Contains("plafond \u2192 plancher", r.Summary);
    }

    [Fact]
    public void Correct_but_unknown_value_flags_the_gap()
    {
        var r = ProcessorPowerStateReport.Evaluate(MinUnknown(), MaxFull());
        Assert.Equal(ProcessorPowerStateReadiness.Correct, r.Readiness);
        Assert.Contains("illisible", r.Summary);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<System.ArgumentNullException>(() => ProcessorPowerStateReport.Evaluate(null!, MaxFull()));
        Assert.Throws<System.ArgumentNullException>(() => ProcessorPowerStateReport.Evaluate(MinLow(), null!));
    }

    [Fact]
    public void Never_promises_fps_over_primary_step_and_summary()
    {
        var mins = new[] { 0, 5, 20, 50, 100, -1 };
        var maxes = new[] { 100, 80, 0, -1 };
        foreach (var m in mins)
            foreach (var x in maxes)
                foreach (var battery in new[] { true, false })
                {
                    var r = ProcessorPowerStateReport.Evaluate(
                        MinimumProcessorStateAdvisor.Advise(m),
                        MaximumProcessorStateAdvisor.Advise(x, battery));
                    Assert.False(string.IsNullOrWhiteSpace(r.PrimaryStep));
                    Assert.False(string.IsNullOrWhiteSpace(r.Summary));
                    Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep), $"PrimaryStep : « {r.PrimaryStep} »");
                    Assert.False(FpsClaimDetector.ContainsClaim(r.Summary), $"Summary : « {r.Summary} »");
                }
    }
}
