using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MouseLiftOffDistanceAdvisorTests
{
    [Fact]
    public void No_symptom_is_fine()
    {
        var a = MouseLiftOffDistanceAdvisor.Advise(cursorJumpsOnReposition: false, trackingCutsOut: false);
        Assert.Equal(MouseLiftOffDistanceVerdict.NoSymptomFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Jumps_only_suggests_lowering_lod()
    {
        var a = MouseLiftOffDistanceAdvisor.Advise(cursorJumpsOnReposition: true, trackingCutsOut: false);
        Assert.Equal(MouseLiftOffDistanceVerdict.JumpsLowerLod, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("abaissez", a.Advice);
    }

    [Fact]
    public void Cutouts_only_suggests_raising_or_calibrating()
    {
        var a = MouseLiftOffDistanceAdvisor.Advise(cursorJumpsOnReposition: false, trackingCutsOut: true);
        Assert.Equal(MouseLiftOffDistanceVerdict.CutsOutRaiseOrCalibrate, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("Remontez", a.Advice);
    }

    [Fact]
    public void Both_symptoms_recommend_recalibration()
    {
        var a = MouseLiftOffDistanceAdvisor.Advise(cursorJumpsOnReposition: true, trackingCutsOut: true);
        Assert.Equal(MouseLiftOffDistanceVerdict.BothCalibrateToSurface, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("Recalibrez", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var jumps in new[] { true, false })
            foreach (var cutsout in new[] { true, false })
            {
                var advice = MouseLiftOffDistanceAdvisor.Advise(jumps, cutsout).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
