using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class VramBudgetReportTests
{
    private static long Gib(double g) => (long)(g * 1024d * 1024d * 1024d);

    // Raccourcis vers les trois sous-conseils réels.
    private static VramCapacityAssessment Cap(double totalGib, TargetResolution res) =>
        VramCapacityAdvisor.Assess(Gib(totalGib), res);

    private static VramHeadroomAdvice Head(double usedGib, double totalGib) =>
        VramHeadroomAdvisor.Advise(usedGib, totalGib);

    private static TextureQualityAdvice Tex(bool vramLimited, bool atMax) =>
        TextureQualityAdvisor.Advise(vramLimited, atMax);

    [Fact]
    public void Runtime_saturation_dominates()
    {
        var head = Head(9.7, 10); // >= 95 % -> Over
        var r = VramBudgetReport.Evaluate(Cap(10, TargetResolution.P1440), head, Tex(false, true));
        Assert.Equal(VramBudgetReadiness.ActionWouldHelp, r.Readiness);
        Assert.Equal(head.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Texture_lever_dominates_when_no_saturation()
    {
        var tex = Tex(false, false); // RaiseForFreeVisuals (marge + pas au max)
        var r = VramBudgetReport.Evaluate(Cap(16, TargetResolution.P1080), Head(5, 10), tex);
        Assert.Equal(VramBudgetReadiness.ActionWouldHelp, r.Readiness);
        Assert.Equal(tex.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Tight_headroom_dominates_over_tight_capacity()
    {
        var head = Head(8.8, 10); // 88 % -> Tight
        var r = VramBudgetReport.Evaluate(Cap(4, TargetResolution.P2160), head, Tex(false, true));
        Assert.Equal(VramBudgetReadiness.ActionWouldHelp, r.Readiness);
        Assert.Equal(head.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Tight_capacity_surfaces_when_runtime_fine()
    {
        var cap = Cap(4, TargetResolution.P2160); // 4 Gio en 4K -> Tight
        var r = VramBudgetReport.Evaluate(cap, Head(3, 10), Tex(false, true));
        Assert.Equal(VramBudgetReadiness.ActionWouldHelp, r.Readiness);
        Assert.Equal(cap.Guidance, r.PrimaryStep);
    }

    [Fact]
    public void Unknown_capacity_yields_unknown_readiness()
    {
        var cap = Cap(10, TargetResolution.Unknown); // résolution inconnue
        var r = VramBudgetReport.Evaluate(cap, Head(4, 10), Tex(false, true));
        Assert.Equal(VramBudgetReadiness.Unknown, r.Readiness);
        Assert.Equal(cap.Guidance, r.PrimaryStep);
    }

    [Fact]
    public void All_comfortable_is_within_budget()
    {
        var tex = Tex(false, true); // MaxedAndFitsIdeal
        var r = VramBudgetReport.Evaluate(Cap(16, TargetResolution.P1080), Head(5, 10), tex);
        Assert.Equal(VramBudgetReadiness.WithinBudget, r.Readiness);
        Assert.Equal(tex.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Null_sub_advices_are_rejected()
    {
        Assert.Throws<ArgumentNullException>(() =>
            VramBudgetReport.Evaluate(null!, Head(5, 10), Tex(false, true)));
        Assert.Throws<ArgumentNullException>(() =>
            VramBudgetReport.Evaluate(Cap(16, TargetResolution.P1080), null!, Tex(false, true)));
        Assert.Throws<ArgumentNullException>(() =>
            VramBudgetReport.Evaluate(Cap(16, TargetResolution.P1080), Head(5, 10), null!));
    }

    [Fact]
    public void Never_promises_fps_on_step_and_summary()
    {
        var caps = new[]
        {
            Cap(4, TargetResolution.P2160), Cap(16, TargetResolution.P1080),
            Cap(10, TargetResolution.Unknown), Cap(8, TargetResolution.P1440)
        };
        var heads = new[] { Head(9.7, 10), Head(8.8, 10), Head(5, 10) };
        var texs = new[] { Tex(true, false), Tex(false, false), Tex(false, true) };

        foreach (var cap in caps)
            foreach (var head in heads)
                foreach (var tex in texs)
                {
                    var r = VramBudgetReport.Evaluate(cap, head, tex);
                    Assert.False(string.IsNullOrWhiteSpace(r.PrimaryStep));
                    Assert.False(string.IsNullOrWhiteSpace(r.Summary));
                    Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep), $"FPS (étape) : « {r.PrimaryStep} »");
                    Assert.False(FpsClaimDetector.ContainsClaim(r.Summary), $"FPS (résumé) : « {r.Summary} »");
                }
    }
}
