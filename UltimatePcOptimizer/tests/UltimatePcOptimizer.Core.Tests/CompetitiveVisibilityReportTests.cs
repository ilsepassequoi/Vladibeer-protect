using System;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class CompetitiveVisibilityReportTests
{
    // Sous-conseils réels, par verdict visé.
    private static VisualClarityAdvice Clutter(bool enabledCompetitive) =>
        VisualClarityEffectsAdvisor.Advise(enabledCompetitive ? 2 : 0, UsageScenario.Competitive);

    private static BloomLensFlareAdvice Bloom(bool disableForClarity) =>
        BloomLensFlareAdvisor.Advise(bloomEnabled: disableForClarity, lensFlareEnabled: false, prioritizeClarity: true);

    private static ShadowBoostAdvice Shadow(bool inactiveCompetitive) =>
        ShadowBoostAdvisor.Advise(shadowBoostActive: !inactiveCompetitive, UsageScenario.Competitive);

    private static DigitalVibranceAdvice Vibrance(bool raiseForVisibility) =>
        DigitalVibranceAdvisor.Advise(VibranceSetting.Default, prioritizeCompetitiveVisibility: raiseForVisibility);

    [Fact]
    public void Clutter_action_dominates()
    {
        var clutter = Clutter(true);
        var r = CompetitiveVisibilityReport.Evaluate(clutter, Bloom(true), Shadow(true), Vibrance(true));
        Assert.Equal(CompetitiveVisibilityReadiness.TweaksCouldImproveVisibility, r.Readiness);
        Assert.Equal(clutter.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Bloom_dominates_when_no_clutter()
    {
        var bloom = Bloom(true);
        var r = CompetitiveVisibilityReport.Evaluate(Clutter(false), bloom, Shadow(true), Vibrance(true));
        Assert.Equal(bloom.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Shadow_dominates_when_no_clutter_or_bloom()
    {
        var shadow = Shadow(true);
        var r = CompetitiveVisibilityReport.Evaluate(Clutter(false), Bloom(false), shadow, Vibrance(true));
        Assert.Equal(shadow.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Vibrance_dominates_last()
    {
        var vibrance = Vibrance(true);
        var r = CompetitiveVisibilityReport.Evaluate(Clutter(false), Bloom(false), Shadow(false), vibrance);
        Assert.Equal(vibrance.Advice, r.PrimaryStep);
    }

    [Fact]
    public void All_clear_is_ready()
    {
        var clutter = Clutter(false);
        var r = CompetitiveVisibilityReport.Evaluate(clutter, Bloom(false), Shadow(false), Vibrance(false));
        Assert.Equal(CompetitiveVisibilityReadiness.ClearForCompetitive, r.Readiness);
        Assert.Equal(clutter.Advice, r.PrimaryStep);
    }

    // Honnêteté clé : des verdicts ChangeSuggested orientés FIDÉLITÉ (hors compétition) ne doivent PAS
    // compter comme des actions de VISIBILITÉ.
    [Fact]
    public void Fidelity_oriented_change_suggestions_are_not_visibility_actions()
    {
        // Ombres actives hors compétition (retour au neutre suggéré) + vibrance boostée en priorité fidélité
        // (redescendre suggéré) : deux ChangeSuggested=true, mais AUCUNE action de visibilité.
        var shadowFidelity = ShadowBoostAdvisor.Advise(shadowBoostActive: true, UsageScenario.General);
        var vibranceFidelity = DigitalVibranceAdvisor.Advise(VibranceSetting.Raised, prioritizeCompetitiveVisibility: false);
        Assert.True(shadowFidelity.ChangeSuggested);
        Assert.True(vibranceFidelity.ChangeSuggested);

        var clutter = Clutter(false);
        var r = CompetitiveVisibilityReport.Evaluate(clutter, Bloom(false), shadowFidelity, vibranceFidelity);
        Assert.Equal(CompetitiveVisibilityReadiness.ClearForCompetitive, r.Readiness);
        Assert.Equal(clutter.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Null_sub_advices_are_rejected()
    {
        Assert.Throws<ArgumentNullException>(() =>
            CompetitiveVisibilityReport.Evaluate(null!, Bloom(false), Shadow(false), Vibrance(false)));
        Assert.Throws<ArgumentNullException>(() =>
            CompetitiveVisibilityReport.Evaluate(Clutter(false), null!, Shadow(false), Vibrance(false)));
        Assert.Throws<ArgumentNullException>(() =>
            CompetitiveVisibilityReport.Evaluate(Clutter(false), Bloom(false), null!, Vibrance(false)));
        Assert.Throws<ArgumentNullException>(() =>
            CompetitiveVisibilityReport.Evaluate(Clutter(false), Bloom(false), Shadow(false), null!));
    }

    [Fact]
    public void Never_promises_fps_on_step_and_summary()
    {
        var clutters = new[] { Clutter(true), Clutter(false), VisualClarityEffectsAdvisor.Advise(2, UsageScenario.General) };
        var blooms = new[] { Bloom(true), Bloom(false), BloomLensFlareAdvisor.Advise(true, true, false) };
        var shadows = new[]
        {
            Shadow(true), Shadow(false),
            ShadowBoostAdvisor.Advise(true, UsageScenario.General),
            ShadowBoostAdvisor.Advise(true, UsageScenario.Competitive)
        };
        var vibrances = new[]
        {
            Vibrance(true), Vibrance(false),
            DigitalVibranceAdvisor.Advise(VibranceSetting.Raised, false),
            DigitalVibranceAdvisor.Advise(VibranceSetting.Maxed, true)
        };

        foreach (var cl in clutters)
            foreach (var bl in blooms)
                foreach (var sb in shadows)
                    foreach (var vi in vibrances)
                    {
                        var r = CompetitiveVisibilityReport.Evaluate(cl, bl, sb, vi);
                        Assert.False(string.IsNullOrWhiteSpace(r.PrimaryStep));
                        Assert.False(string.IsNullOrWhiteSpace(r.Summary));
                        Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep), $"FPS (étape) : « {r.PrimaryStep} »");
                        Assert.False(FpsClaimDetector.ContainsClaim(r.Summary), $"FPS (résumé) : « {r.Summary} »");
                    }
    }
}
