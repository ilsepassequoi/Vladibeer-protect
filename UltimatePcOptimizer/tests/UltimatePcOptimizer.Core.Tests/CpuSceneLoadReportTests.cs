using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class CpuSceneLoadReportTests
{
    private static DrawDistanceAdvice Draw(bool flagged) =>
        flagged
            ? DrawDistanceAdvisor.Advise(cpuBoundWantsMoreFrames: true, atMaxDistance: true, competitiveNeedsVisibility: false)
            : DrawDistanceAdvisor.Advise(cpuBoundWantsMoreFrames: false, atMaxDistance: true, competitiveNeedsVisibility: false);

    private static CrowdDensityAdvice Crowd(bool flagged) =>
        flagged
            ? CrowdDensityAdvisor.Advise(CrowdDensityLevel.High, cpuBound: true)
            : CrowdDensityAdvisor.Advise(CrowdDensityLevel.Low, cpuBound: false);

    private static PhysicsQualityAdvice PhysicsCpu(bool flagged) =>
        flagged
            ? PhysicsQualityAdvisor.Advise(PhysicsQualityLevel.High, cpuBound: true, advancedGpuPhysicsEnabled: false)
            : PhysicsQualityAdvisor.Advise(PhysicsQualityLevel.Low, cpuBound: false, advancedGpuPhysicsEnabled: false);

    // Effets physiques avancés GPU : ChangeSuggested est vrai, mais c'est un levier GPU — à NE PAS compter.
    private static PhysicsQualityAdvice PhysicsGpuOnly() =>
        PhysicsQualityAdvisor.Advise(PhysicsQualityLevel.High, cpuBound: false, advancedGpuPhysicsEnabled: true);

    [Fact]
    public void All_flagged_reports_three_and_reuses_draw_distance_step()
    {
        var a = CpuSceneLoadReport.Evaluate(Draw(true), Crowd(true), PhysicsCpu(true));
        Assert.Equal(CpuSceneLoadReadiness.LeversFlagged, a.Readiness);
        Assert.Equal(3, a.FlaggedLeverCount);
        Assert.Equal(Draw(true).Advice, a.PrimaryStep);
    }

    [Fact]
    public void None_flagged_reports_zero_and_balanced_step()
    {
        var a = CpuSceneLoadReport.Evaluate(Draw(false), Crowd(false), PhysicsCpu(false));
        Assert.Equal(CpuSceneLoadReadiness.NoLeverFlagged, a.Readiness);
        Assert.Equal(0, a.FlaggedLeverCount);
        Assert.Contains("Aucun levier de charge CPU", a.PrimaryStep);
    }

    [Fact]
    public void Only_crowd_flagged_reuses_crowd_step()
    {
        var a = CpuSceneLoadReport.Evaluate(Draw(false), Crowd(true), PhysicsCpu(false));
        Assert.Equal(1, a.FlaggedLeverCount);
        Assert.Equal(Crowd(true).Advice, a.PrimaryStep);
    }

    [Fact]
    public void Advanced_gpu_physics_is_not_counted_as_cpu_lever()
    {
        var a = CpuSceneLoadReport.Evaluate(Draw(false), Crowd(false), PhysicsGpuOnly());
        Assert.Equal(CpuSceneLoadReadiness.NoLeverFlagged, a.Readiness);
        Assert.Equal(0, a.FlaggedLeverCount);
        Assert.Contains("Aucun levier de charge CPU", a.PrimaryStep);
    }

    [Fact]
    public void Order_prefers_draw_distance_over_physics()
    {
        var a = CpuSceneLoadReport.Evaluate(Draw(true), Crowd(false), PhysicsCpu(true));
        Assert.Equal(2, a.FlaggedLeverCount);
        Assert.Equal(Draw(true).Advice, a.PrimaryStep);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<ArgumentNullException>(() =>
            CpuSceneLoadReport.Evaluate(null!, Crowd(false), PhysicsCpu(false)));
        Assert.Throws<ArgumentNullException>(() =>
            CpuSceneLoadReport.Evaluate(Draw(false), null!, PhysicsCpu(false)));
        Assert.Throws<ArgumentNullException>(() =>
            CpuSceneLoadReport.Evaluate(Draw(false), Crowd(false), null!));
    }

    [Fact]
    public void Never_promises_fps_over_step_and_summary()
    {
        foreach (var d in new[] { true, false })
            foreach (var c in new[] { true, false })
                foreach (var p in new[] { true, false })
                {
                    var a = CpuSceneLoadReport.Evaluate(Draw(d), Crowd(c), PhysicsCpu(p));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.PrimaryStep), $"FPS dans l'étape : « {a.PrimaryStep} »");
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Summary), $"FPS dans le résumé : « {a.Summary} »");
                }
        // Inclut le cas GPU PhysX pour la couverture anti-FPS.
        var g = CpuSceneLoadReport.Evaluate(Draw(true), Crowd(true), PhysicsGpuOnly());
        Assert.False(FpsClaimDetector.ContainsClaim(g.PrimaryStep));
        Assert.False(FpsClaimDetector.ContainsClaim(g.Summary));
    }
}
