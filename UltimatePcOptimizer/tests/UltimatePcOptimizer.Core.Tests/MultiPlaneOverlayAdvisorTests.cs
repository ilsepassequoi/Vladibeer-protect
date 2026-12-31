using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MultiPlaneOverlayAdvisorTests
{
    [Fact]
    public void No_symptoms_and_default_leaves_mpo_on()
    {
        var a = MultiPlaneOverlayAdvisor.Advise(flickerSymptomsReported: false, mpoWorkaroundApplied: false);
        Assert.Equal(MpoVerdict.NoSymptomsLeaveDefault, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("par précaution", a.Advice);
    }

    [Fact]
    public void Symptoms_without_workaround_suggest_trying_the_documented_fix()
    {
        var a = MultiPlaneOverlayAdvisor.Advise(flickerSymptomsReported: true, mpoWorkaroundApplied: false);
        Assert.Equal(MpoVerdict.SymptomsTryDisabling, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("réversible", a.Advice);
    }

    [Fact]
    public void Workaround_active_without_symptoms_is_kept_but_retest_after_driver()
    {
        var a = MultiPlaneOverlayAdvisor.Advise(flickerSymptomsReported: false, mpoWorkaroundApplied: true);
        Assert.Equal(MpoVerdict.WorkaroundActiveNoSymptoms, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("mise à jour de pilote", a.Advice);
    }

    [Fact]
    public void Workaround_active_but_still_symptoms_advises_reverting_and_looking_elsewhere()
    {
        var a = MultiPlaneOverlayAdvisor.Advise(flickerSymptomsReported: true, mpoWorkaroundApplied: true);
        Assert.Equal(MpoVerdict.WorkaroundActiveStillSymptoms, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("probablement pas la cause", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_states()
    {
        foreach (var symptoms in new[] { true, false })
            foreach (var applied in new[] { true, false })
            {
                var advice = MultiPlaneOverlayAdvisor.Advise(symptoms, applied).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
