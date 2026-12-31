using System;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class WindowsDisplayConfigReportTests
{
    private static RefreshRateSelectionAdvice RefreshAtMax() => RefreshRateSelectionAdvisor.Advise(144, 144);
    private static RefreshRateSelectionAdvice RefreshBelow() => RefreshRateSelectionAdvisor.Advise(144, 60);

    private static DisplayScalingModeAdvice ScalingCorrect() =>
        DisplayScalingModeAdvisor.Advise(false, DisplayScalingMode.AspectRatio, UsageScenario.General);
    private static DisplayScalingModeAdvice ScalingDistorts() =>
        DisplayScalingModeAdvisor.Advise(false, DisplayScalingMode.FullScreenStretch, UsageScenario.General);

    [Fact]
    public void Both_correct_is_correct_and_anchors_on_refresh()
    {
        var refresh = RefreshAtMax();
        var r = WindowsDisplayConfigReport.Evaluate(refresh, ScalingCorrect());
        Assert.Equal(WindowsDisplayConfigReadiness.Correct, r.Readiness);
        Assert.Equal(refresh.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Refresh_below_max_takes_priority()
    {
        var refresh = RefreshBelow();
        var r = WindowsDisplayConfigReport.Evaluate(refresh, ScalingDistorts());
        Assert.Equal(WindowsDisplayConfigReadiness.ActionWouldImprove, r.Readiness);
        Assert.Equal(refresh.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Scaling_only_action_surfaces_scaling_step()
    {
        var scaling = ScalingDistorts();
        var r = WindowsDisplayConfigReport.Evaluate(RefreshAtMax(), scaling);
        Assert.Equal(WindowsDisplayConfigReadiness.ActionWouldImprove, r.Readiness);
        Assert.Equal(scaling.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Summary_lists_both_dimensions_with_arrow()
    {
        var r = WindowsDisplayConfigReport.Evaluate(RefreshBelow(), ScalingCorrect());
        Assert.Contains("Frequence selectionnee", r.Summary);
        Assert.Contains("Mise a l'echelle", r.Summary);
        Assert.Contains("\u2192", r.Summary);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<ArgumentNullException>(() => WindowsDisplayConfigReport.Evaluate(null!, ScalingCorrect()));
        Assert.Throws<ArgumentNullException>(() => WindowsDisplayConfigReport.Evaluate(RefreshAtMax(), null!));
    }

    [Fact]
    public void Never_promises_fps_across_a_grid()
    {
        int[] maxes = { 0, 60, 144, 240 };
        int[] selected = { 0, 60, 144 };
        var modes = new[] { DisplayScalingMode.AspectRatio, DisplayScalingMode.FullScreenStretch,
            DisplayScalingMode.NoScalingCentered };
        var scenarios = new[] { UsageScenario.General, UsageScenario.Competitive, UsageScenario.Streaming,
            UsageScenario.Mixed };

        foreach (var m in maxes)
            foreach (var s in selected)
                foreach (var native in new[] { true, false })
                    foreach (var mode in modes)
                        foreach (var scenario in scenarios)
                        {
                            var refresh = RefreshRateSelectionAdvisor.Advise(m, s);
                            var scaling = DisplayScalingModeAdvisor.Advise(native, mode, scenario);
                            var r = WindowsDisplayConfigReport.Evaluate(refresh, scaling);
                            Assert.False(string.IsNullOrWhiteSpace(r.PrimaryStep));
                            Assert.False(string.IsNullOrWhiteSpace(r.Summary));
                            Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep), $"PrimaryStep : « {r.PrimaryStep} »");
                            Assert.False(FpsClaimDetector.ContainsClaim(r.Summary), $"Summary : « {r.Summary} »");
                        }
    }
}
