using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MouseTrackingReportTests
{
    private static MouseSurfaceAdvice Surface(bool suitable, bool symptom)
        => MouseSurfaceAdvisor.Advise(surfaceSuitable: suitable, trackingSymptomObserved: symptom);

    private static MouseLiftOffDistanceAdvice Lod(bool jumps, bool cutsout)
        => MouseLiftOffDistanceAdvisor.Advise(cursorJumpsOnReposition: jumps, trackingCutsOut: cutsout);

    [Fact]
    public void Both_fine_is_reliable_and_anchors_on_surface()
    {
        var surface = Surface(suitable: true, symptom: false);   // SuitableNoSymptomFine, no change
        var lod = Lod(jumps: false, cutsout: false);             // NoSymptomFine, no change
        var r = MouseTrackingReport.Evaluate(surface, lod);
        Assert.Equal(MouseTrackingReadiness.Reliable, r.Readiness);
        Assert.Equal(surface.Advice, r.PrimaryStep);
        Assert.Contains("Suivi fiable", r.Summary);
    }

    [Fact]
    public void Surface_action_only_prioritises_surface()
    {
        var surface = Surface(suitable: false, symptom: true);   // UnsuitableWithSymptomUsePad, change
        var lod = Lod(jumps: false, cutsout: false);             // no change
        var r = MouseTrackingReport.Evaluate(surface, lod);
        Assert.Equal(MouseTrackingReadiness.ActionWouldImprove, r.Readiness);
        Assert.Equal(surface.Advice, r.PrimaryStep);
        Assert.Contains("Priorite : la surface", r.Summary);
    }

    [Fact]
    public void Lod_action_only_prioritises_lod()
    {
        var surface = Surface(suitable: true, symptom: false);   // no change
        var lod = Lod(jumps: true, cutsout: false);              // JumpsLowerLod, change
        var r = MouseTrackingReport.Evaluate(surface, lod);
        Assert.Equal(MouseTrackingReadiness.ActionWouldImprove, r.Readiness);
        Assert.Equal(lod.Advice, r.PrimaryStep);
        Assert.Contains("Priorite : la LOD", r.Summary);
    }

    [Fact]
    public void Both_actions_put_surface_first()
    {
        var surface = Surface(suitable: false, symptom: true);   // change
        var lod = Lod(jumps: true, cutsout: true);               // BothCalibrateToSurface, change
        var r = MouseTrackingReport.Evaluate(surface, lod);
        Assert.Equal(MouseTrackingReadiness.ActionWouldImprove, r.Readiness);
        Assert.Equal(surface.Advice, r.PrimaryStep);
        Assert.Contains("surface \u2192 LOD", r.Summary);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        var surface = Surface(suitable: true, symptom: false);
        var lod = Lod(jumps: false, cutsout: false);
        Assert.Throws<ArgumentNullException>(() => MouseTrackingReport.Evaluate(null!, lod));
        Assert.Throws<ArgumentNullException>(() => MouseTrackingReport.Evaluate(surface, null!));
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var suitable in new[] { true, false })
            foreach (var symptom in new[] { true, false })
                foreach (var jumps in new[] { true, false })
                    foreach (var cutsout in new[] { true, false })
                    {
                        var r = MouseTrackingReport.Evaluate(Surface(suitable, symptom), Lod(jumps, cutsout));
                        Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep), $"PrimaryStep : {r.PrimaryStep}");
                        Assert.False(FpsClaimDetector.ContainsClaim(r.Summary), $"Summary : {r.Summary}");
                    }
    }
}
