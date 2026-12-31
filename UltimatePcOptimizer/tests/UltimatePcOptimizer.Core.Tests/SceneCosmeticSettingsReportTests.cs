using System;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class SceneCosmeticSettingsReportTests
{
    private static ParticleQualityAdvice Particles(bool flagged) =>
        flagged
            ? ParticleQualityAdvisor.Advise(ParticleQualityLevel.High, gpuBound: true, UsageScenario.General)
            : ParticleQualityAdvisor.Advise(ParticleQualityLevel.Low, gpuBound: false, UsageScenario.General);

    private static WaterQualityAdvice Water(bool flagged) =>
        flagged
            ? WaterQualityAdvisor.Advise(WaterQualityLevel.High, gpuBound: true)
            : WaterQualityAdvisor.Advise(WaterQualityLevel.Low, gpuBound: false);

    private static FoliageQualityAdvice Foliage(bool flagged) =>
        flagged
            ? FoliageQualityAdvisor.Advise(FoliageQualityLevel.High, performanceBound: true, UsageScenario.General)
            : FoliageQualityAdvisor.Advise(FoliageQualityLevel.Low, performanceBound: false, UsageScenario.General);

    private static HairQualityAdvice Hair(bool flagged) =>
        flagged
            ? HairQualityAdvisor.Advise(HairQualityLevel.HighStrandBased, gpuBound: true)
            : HairQualityAdvisor.Advise(HairQualityLevel.Low, gpuBound: false);

    [Fact]
    public void All_flagged_reports_four_and_reuses_particles_step()
    {
        var a = SceneCosmeticSettingsReport.Evaluate(Particles(true), Water(true), Foliage(true), Hair(true));
        Assert.Equal(SceneCosmeticReadiness.LeversFlagged, a.Readiness);
        Assert.Equal(4, a.FlaggedLeverCount);
        Assert.Equal(Particles(true).Advice, a.PrimaryStep);
    }

    [Fact]
    public void None_flagged_reports_zero_and_balanced_step()
    {
        var a = SceneCosmeticSettingsReport.Evaluate(Particles(false), Water(false), Foliage(false), Hair(false));
        Assert.Equal(SceneCosmeticReadiness.NoLeverFlagged, a.Readiness);
        Assert.Equal(0, a.FlaggedLeverCount);
        Assert.Contains("Aucun levier cosmétique", a.PrimaryStep);
    }

    [Fact]
    public void Only_water_flagged_reuses_water_step()
    {
        var a = SceneCosmeticSettingsReport.Evaluate(Particles(false), Water(true), Foliage(false), Hair(false));
        Assert.Equal(1, a.FlaggedLeverCount);
        Assert.Equal(Water(true).Advice, a.PrimaryStep);
    }

    [Fact]
    public void Order_prefers_particles_over_later_levers()
    {
        var a = SceneCosmeticSettingsReport.Evaluate(Particles(true), Water(false), Foliage(false), Hair(true));
        Assert.Equal(2, a.FlaggedLeverCount);
        Assert.Equal(Particles(true).Advice, a.PrimaryStep);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<ArgumentNullException>(() =>
            SceneCosmeticSettingsReport.Evaluate(null!, Water(false), Foliage(false), Hair(false)));
        Assert.Throws<ArgumentNullException>(() =>
            SceneCosmeticSettingsReport.Evaluate(Particles(false), null!, Foliage(false), Hair(false)));
        Assert.Throws<ArgumentNullException>(() =>
            SceneCosmeticSettingsReport.Evaluate(Particles(false), Water(false), null!, Hair(false)));
        Assert.Throws<ArgumentNullException>(() =>
            SceneCosmeticSettingsReport.Evaluate(Particles(false), Water(false), Foliage(false), null!));
    }

    [Fact]
    public void Never_promises_fps_over_step_and_summary()
    {
        foreach (var p in new[] { true, false })
            foreach (var w in new[] { true, false })
                foreach (var f in new[] { true, false })
                    foreach (var h in new[] { true, false })
                    {
                        var a = SceneCosmeticSettingsReport.Evaluate(Particles(p), Water(w), Foliage(f), Hair(h));
                        Assert.False(FpsClaimDetector.ContainsClaim(a.PrimaryStep), $"FPS dans l'étape : « {a.PrimaryStep} »");
                        Assert.False(FpsClaimDetector.ContainsClaim(a.Summary), $"FPS dans le résumé : « {a.Summary} »");
                    }
    }
}
