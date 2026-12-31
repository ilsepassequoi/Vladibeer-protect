using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class AngleSnappingAdvisorTests
{
    [Fact]
    public void Both_off_is_ideal()
    {
        var a = AngleSnappingAdvisor.Advise(angleSnappingEnabled: false, mouseSmoothingEnabled: false);
        Assert.Equal(AngleSnappingVerdict.BothOffIdeal, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Angle_snapping_on_suggests_disabling_it()
    {
        var a = AngleSnappingAdvisor.Advise(angleSnappingEnabled: true, mouseSmoothingEnabled: false);
        Assert.Equal(AngleSnappingVerdict.DisableAngleSnapping, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("prédiction", a.Advice);
    }

    [Fact]
    public void Smoothing_on_suggests_disabling_it()
    {
        var a = AngleSnappingAdvisor.Advise(angleSnappingEnabled: false, mouseSmoothingEnabled: true);
        Assert.Equal(AngleSnappingVerdict.DisableSmoothing, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("latence", a.Advice);
    }

    [Fact]
    public void Both_on_suggests_disabling_both()
    {
        var a = AngleSnappingAdvisor.Advise(angleSnappingEnabled: true, mouseSmoothingEnabled: true);
        Assert.Equal(AngleSnappingVerdict.DisableBoth, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("les deux", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var snap in new[] { true, false })
            foreach (var smooth in new[] { true, false })
            {
                var advice = AngleSnappingAdvisor.Advise(snap, smooth).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
