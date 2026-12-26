using System;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class RenderScaleCoherenceReportTests
{
    // Reconstruction activée (goulot GPU, mode Qualité, jeu compatible).
    private static UpscalingAdvice UpscalingOn() =>
        UpscalingAdvisor.Advise(gameSupportsUpscaling: true, gpuBound: true,
            UpscalingQualityMode.Quality, UsageScenario.General);

    // Reconstruction désactivée mais proposée → conseil d'essayer (ChangeSuggested peut être vrai).
    private static UpscalingAdvice UpscalingOff() =>
        UpscalingAdvisor.Advise(gameSupportsUpscaling: false, gpuBound: false,
            UpscalingQualityMode.Off, UsageScenario.General);

    private static DownsamplingAdvice DownsamplingOn(UsageScenario scenario = UsageScenario.General, bool headroom = true) =>
        DownsamplingAdvisor.Advise(downsamplingActive: true, gpuHasHeadroom: headroom, scenario);

    private static DownsamplingAdvice DownsamplingOff(UsageScenario scenario = UsageScenario.General) =>
        DownsamplingAdvisor.Advise(downsamplingActive: false, gpuHasHeadroom: true, scenario);

    [Fact]
    public void Null_upscaling_throws()
    {
        Assert.Throws<ArgumentNullException>(() => RenderScaleCoherenceReport.Evaluate(null!, DownsamplingOff()));
    }

    [Fact]
    public void Null_downsampling_throws()
    {
        Assert.Throws<ArgumentNullException>(() => RenderScaleCoherenceReport.Evaluate(UpscalingOff(), null!));
    }

    [Fact]
    public void Both_active_is_flagged_as_contradiction()
    {
        var r = RenderScaleCoherenceReport.Evaluate(UpscalingOn(), DownsamplingOn());
        Assert.True(r.Contradiction);
        Assert.Equal(RenderScaleReadiness.ActionWouldImprove, r.Readiness);
        Assert.Contains("sens inverse", r.PrimaryStep);
    }

    [Fact]
    public void Contradiction_takes_priority_over_sub_advice_text()
    {
        // suréchantillonnage sans marge → ChangeSuggested, mais la contradiction prime
        var r = RenderScaleCoherenceReport.Evaluate(UpscalingOn(), DownsamplingOn(UsageScenario.General, headroom: false));
        Assert.True(r.Contradiction);
        Assert.Contains("ET suréchantillonnage", r.PrimaryStep);
    }

    [Fact]
    public void Downsampling_action_without_contradiction_reuses_its_text()
    {
        // reconstruction non proposée (off), suréchantillonnage actif sans marge compétition → ChangeSuggested
        var downs = DownsamplingOn(UsageScenario.Competitive, headroom: false);
        var r = RenderScaleCoherenceReport.Evaluate(UpscalingOff(), downs);
        Assert.False(r.Contradiction);
        Assert.Equal(RenderScaleReadiness.ActionWouldImprove, r.Readiness);
        Assert.Equal(downs.Advice, r.PrimaryStep);
    }

    [Fact]
    public void All_coherent_is_coherent_no_contradiction()
    {
        var up = UpscalingOff();           // non proposée, pas de changement forcé
        var down = DownsamplingOff();      // désactivé avec marge → option, pas de changement
        var r = RenderScaleCoherenceReport.Evaluate(up, down);
        Assert.False(r.Contradiction);
        if (!up.ChangeSuggested && !down.ChangeSuggested)
            Assert.Equal(RenderScaleReadiness.Coherent, r.Readiness);
    }

    [Fact]
    public void Summary_lists_both_sub_verdicts()
    {
        var r = RenderScaleCoherenceReport.Evaluate(UpscalingOn(), DownsamplingOff());
        Assert.Contains("Reconstruction :", r.Summary);
        Assert.Contains("Surechantillonnage :", r.Summary);
    }

    [Fact]
    public void Never_promises_fps_across_combinations()
    {
        var upscalings = new[]
        {
            UpscalingAdvisor.Advise(true, true, UpscalingQualityMode.Quality, UsageScenario.General),
            UpscalingAdvisor.Advise(true, true, UpscalingQualityMode.Performance, UsageScenario.Competitive),
            UpscalingAdvisor.Advise(true, true, UpscalingQualityMode.Off, UsageScenario.General),
            UpscalingAdvisor.Advise(false, false, UpscalingQualityMode.Off, UsageScenario.General),
            UpscalingAdvisor.Advise(true, false, UpscalingQualityMode.Off, UsageScenario.Streaming)
        };

        foreach (var up in upscalings)
            foreach (var active in new[] { true, false })
                foreach (var headroom in new[] { true, false })
                    foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive,
                                 UsageScenario.Streaming, UsageScenario.Mixed })
                    {
                        var down = DownsamplingAdvisor.Advise(active, headroom, scenario);
                        var r = RenderScaleCoherenceReport.Evaluate(up, down);
                        Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep), $"FPS dans l'étape : « {r.PrimaryStep} »");
                        Assert.False(FpsClaimDetector.ContainsClaim(r.Summary), $"FPS dans le résumé : « {r.Summary} »");
                    }
    }
}
