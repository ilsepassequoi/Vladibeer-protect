using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class GraphicsLeverRouterReportTests
{
    private static VramBudgetAssessment Vram(VramBudgetReadiness r) =>
        new(r, "VRAM step", "VRAM summary");

    private static CpuSceneLoadAssessment Cpu(bool flagged) =>
        new(flagged ? CpuSceneLoadReadiness.LeversFlagged : CpuSceneLoadReadiness.NoLeverFlagged,
            flagged ? 1 : 0, "CPU step", "CPU summary");

    private static GraphicsSettingsAssessment Structural(bool flagged) =>
        new(flagged ? GraphicsSettingsReadiness.ActionWouldFreeBudget : GraphicsSettingsReadiness.Balanced,
            "STRUCT step", "STRUCT summary");

    private static SceneCosmeticSettingsAssessment Cosmetic(bool flagged) =>
        new(flagged ? SceneCosmeticReadiness.LeversFlagged : SceneCosmeticReadiness.NoLeverFlagged,
            flagged ? 1 : 0, "COSMETIC step", "COSMETIC summary");

    [Fact]
    public void All_flagged_routes_to_vram_first()
    {
        var a = GraphicsLeverRouterReport.Evaluate(
            Vram(VramBudgetReadiness.ActionWouldHelp), Cpu(true), Structural(true), Cosmetic(true));
        Assert.Equal(GraphicsLeverRouterReadiness.ClustersToAddress, a.Readiness);
        Assert.Equal(4, a.FlaggedClusterCount);
        Assert.Equal("VRAM step", a.PrimaryStep);
    }

    [Fact]
    public void None_flagged_vram_within_budget_is_all_balanced()
    {
        var a = GraphicsLeverRouterReport.Evaluate(
            Vram(VramBudgetReadiness.WithinBudget), Cpu(false), Structural(false), Cosmetic(false));
        Assert.Equal(GraphicsLeverRouterReadiness.AllBalanced, a.Readiness);
        Assert.Equal(0, a.FlaggedClusterCount);
        Assert.Contains("Rien de prioritaire", a.PrimaryStep);
    }

    [Fact]
    public void None_flagged_vram_unknown_is_unknown()
    {
        var a = GraphicsLeverRouterReport.Evaluate(
            Vram(VramBudgetReadiness.Unknown), Cpu(false), Structural(false), Cosmetic(false));
        Assert.Equal(GraphicsLeverRouterReadiness.Unknown, a.Readiness);
        Assert.Equal(0, a.FlaggedClusterCount);
        Assert.Contains("n'a pas pu être situé", a.PrimaryStep);
    }

    [Fact]
    public void Only_cpu_flagged_routes_to_cpu()
    {
        var a = GraphicsLeverRouterReport.Evaluate(
            Vram(VramBudgetReadiness.WithinBudget), Cpu(true), Structural(false), Cosmetic(false));
        Assert.Equal(1, a.FlaggedClusterCount);
        Assert.Equal("CPU step", a.PrimaryStep);
    }

    [Fact]
    public void Order_prefers_vram_over_structural()
    {
        var a = GraphicsLeverRouterReport.Evaluate(
            Vram(VramBudgetReadiness.ActionWouldHelp), Cpu(false), Structural(true), Cosmetic(false));
        Assert.Equal(2, a.FlaggedClusterCount);
        Assert.Equal("VRAM step", a.PrimaryStep);
    }

    [Fact]
    public void Structural_preferred_over_cosmetic_when_no_vram_or_cpu()
    {
        var a = GraphicsLeverRouterReport.Evaluate(
            Vram(VramBudgetReadiness.WithinBudget), Cpu(false), Structural(true), Cosmetic(true));
        Assert.Equal(2, a.FlaggedClusterCount);
        Assert.Equal("STRUCT step", a.PrimaryStep);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<ArgumentNullException>(() => GraphicsLeverRouterReport.Evaluate(
            null!, Cpu(false), Structural(false), Cosmetic(false)));
        Assert.Throws<ArgumentNullException>(() => GraphicsLeverRouterReport.Evaluate(
            Vram(VramBudgetReadiness.WithinBudget), null!, Structural(false), Cosmetic(false)));
        Assert.Throws<ArgumentNullException>(() => GraphicsLeverRouterReport.Evaluate(
            Vram(VramBudgetReadiness.WithinBudget), Cpu(false), null!, Cosmetic(false)));
        Assert.Throws<ArgumentNullException>(() => GraphicsLeverRouterReport.Evaluate(
            Vram(VramBudgetReadiness.WithinBudget), Cpu(false), Structural(false), null!));
    }

    [Fact]
    public void Never_promises_fps_over_step_and_summary()
    {
        foreach (var vr in new[] { VramBudgetReadiness.WithinBudget, VramBudgetReadiness.ActionWouldHelp, VramBudgetReadiness.Unknown })
            foreach (var c in new[] { true, false })
                foreach (var s in new[] { true, false })
                    foreach (var co in new[] { true, false })
                    {
                        var a = GraphicsLeverRouterReport.Evaluate(Vram(vr), Cpu(c), Structural(s), Cosmetic(co));
                        Assert.False(FpsClaimDetector.ContainsClaim(a.PrimaryStep), $"FPS dans l'étape : « {a.PrimaryStep} »");
                        Assert.False(FpsClaimDetector.ContainsClaim(a.Summary), $"FPS dans le résumé : « {a.Summary} »");
                    }
    }
}
