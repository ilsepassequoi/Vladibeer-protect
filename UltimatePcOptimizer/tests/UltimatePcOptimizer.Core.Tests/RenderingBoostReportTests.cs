using System;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class RenderingBoostReportTests
{
    private static UpscalingAdvice Up(bool supported, bool gpuBound, UpscalingQualityMode mode) =>
        UpscalingAdvisor.Advise(supported, gpuBound, mode, UsageScenario.General);

    private static FrameGenerationAdvice Fg(bool supported, bool baseOk, bool enabled, UsageScenario scenario) =>
        FrameGenerationAdvisor.Advise(supported, baseOk, enabled, scenario);

    [Fact]
    public void Neither_supported_means_no_levers()
    {
        var r = RenderingBoostReport.Evaluate(
            Up(false, true, UpscalingQualityMode.Off),
            Fg(false, true, false, UsageScenario.General));
        Assert.Equal(RenderingBoostReadiness.NoLeversAvailable, r.Readiness);
        Assert.Contains("aucun levier disponible", r.Summary);
    }

    [Fact]
    public void Reconstruction_action_takes_priority_over_frame_generation()
    {
        var up = Up(true, true, UpscalingQualityMode.Off);          // ChangeSuggested = true (essayer Qualité)
        var fg = Fg(true, true, true, UsageScenario.Competitive);   // ChangeSuggested = true (désactiver)
        var r = RenderingBoostReport.Evaluate(up, fg);
        Assert.Equal(RenderingBoostReadiness.ActionRecommended, r.Readiness);
        Assert.Equal(up.Advice, r.PrimaryStep); // la reconstruction passe en premier
    }

    [Fact]
    public void Frame_generation_action_used_when_no_reconstruction_action()
    {
        var up = Up(true, true, UpscalingQualityMode.Quality);      // ChangeSuggested = false
        var fg = Fg(true, true, true, UsageScenario.Competitive);   // ChangeSuggested = true
        var r = RenderingBoostReport.Evaluate(up, fg);
        Assert.Equal(RenderingBoostReadiness.ActionRecommended, r.Readiness);
        Assert.Equal(fg.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Both_settled_is_levers_settled_with_reconstruction_step()
    {
        var up = Up(true, true, UpscalingQualityMode.Quality);      // false
        var fg = Fg(true, true, false, UsageScenario.General);      // option, false
        var r = RenderingBoostReport.Evaluate(up, fg);
        Assert.Equal(RenderingBoostReadiness.LeversSettled, r.Readiness);
        Assert.Equal(up.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Summary_lists_both_sub_verdicts_and_the_ordering_rule()
    {
        var r = RenderingBoostReport.Evaluate(
            Up(true, true, UpscalingQualityMode.Off),
            Fg(true, true, false, UsageScenario.General));
        Assert.Contains("Reconstruction :", r.Summary);
        Assert.Contains("Generation d'images :", r.Summary);
        Assert.Contains("d'abord la reconstruction", r.Summary);
    }

    [Fact]
    public void Evaluate_rejects_null_sub_advices()
    {
        Assert.Throws<ArgumentNullException>(() =>
            RenderingBoostReport.Evaluate(null!, Fg(true, true, false, UsageScenario.General)));
        Assert.Throws<ArgumentNullException>(() =>
            RenderingBoostReport.Evaluate(Up(true, true, UpscalingQualityMode.Off), null!));
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var upSupported in new[] { true, false })
            foreach (var gpuBound in new[] { true, false })
                foreach (var mode in new[] { UpscalingQualityMode.Off, UpscalingQualityMode.Quality,
                             UpscalingQualityMode.Performance })
                    foreach (var fgSupported in new[] { true, false })
                        foreach (var baseOk in new[] { true, false })
                            foreach (var enabled in new[] { true, false })
                                foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive,
                                             UsageScenario.Mixed })
                                {
                                    var r = RenderingBoostReport.Evaluate(
                                        Up(upSupported, gpuBound, mode),
                                        Fg(fgSupported, baseOk, enabled, scenario));
                                    Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep),
                                        $"Promesse de FPS (étape) : « {r.PrimaryStep} »");
                                    Assert.False(FpsClaimDetector.ContainsClaim(r.Summary),
                                        $"Promesse de FPS (résumé) : « {r.Summary} »");
                                }
    }
}
