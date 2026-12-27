using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class PsuAdequacyAdvisorTests
{
    [Fact]
    public void Adequate_and_stable_is_fine()
    {
        var a = PsuAdequacyAdvisor.Advise(instabilityUnderLoadObserved: false, psuMeetsRecommendedWattage: true);
        Assert.Equal(PsuAdequacyVerdict.AdequateNoSymptom, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("n'ajoute pas de performance", a.Advice);
    }

    [Fact]
    public void Underspec_but_stable_is_latent_risk()
    {
        var a = PsuAdequacyAdvisor.Advise(instabilityUnderLoadObserved: false, psuMeetsRecommendedWattage: false);
        Assert.Equal(PsuAdequacyVerdict.UnderspecButStableMonitor, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("risque", a.Advice);
    }

    [Fact]
    public void Underspec_with_instability_is_likely_culprit()
    {
        var a = PsuAdequacyAdvisor.Advise(instabilityUnderLoadObserved: true, psuMeetsRecommendedWattage: false);
        Assert.Equal(PsuAdequacyVerdict.UnderspecLikelyCulprit, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("coupable probable", a.Advice);
    }

    [Fact]
    public void Adequate_with_instability_points_elsewhere()
    {
        var a = PsuAdequacyAdvisor.Advise(instabilityUnderLoadObserved: true, psuMeetsRecommendedWattage: true);
        Assert.Equal(PsuAdequacyVerdict.AdequateLookElsewhere, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("cherchez ailleurs", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var instability in new[] { true, false })
            foreach (var meets in new[] { true, false })
            {
                var advice = PsuAdequacyAdvisor.Advise(instability, meets).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
