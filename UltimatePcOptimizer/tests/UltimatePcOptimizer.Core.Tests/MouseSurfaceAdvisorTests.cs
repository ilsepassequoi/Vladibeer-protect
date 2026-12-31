using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MouseSurfaceAdvisorTests
{
    [Fact]
    public void Suitable_no_symptom_is_fine()
    {
        var a = MouseSurfaceAdvisor.Advise(surfaceSuitable: true, trackingSymptomObserved: false);
        Assert.Equal(MouseSurfaceVerdict.SuitableNoSymptomFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Suitable_with_symptom_is_investigative_not_a_pad_change()
    {
        var a = MouseSurfaceAdvisor.Advise(surfaceSuitable: true, trackingSymptomObserved: true);
        Assert.Equal(MouseSurfaceVerdict.SuitableButSymptomInvestigate, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Unsuitable_without_symptom_is_optional()
    {
        var a = MouseSurfaceAdvisor.Advise(surfaceSuitable: false, trackingSymptomObserved: false);
        Assert.Equal(MouseSurfaceVerdict.UnsuitableNoSymptomOptional, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Unsuitable_with_symptom_suggests_a_suitable_pad()
    {
        var a = MouseSurfaceAdvisor.Advise(surfaceSuitable: false, trackingSymptomObserved: true);
        Assert.Equal(MouseSurfaceVerdict.UnsuitableWithSymptomUsePad, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("tapis", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var suitable in new[] { true, false })
            foreach (var symptom in new[] { true, false })
            {
                var advice = MouseSurfaceAdvisor.Advise(suitable, symptom).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
