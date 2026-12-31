using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class FullscreenOptimizationsAdvisorTests
{
    [Fact]
    public void Enabled_no_symptom_is_kept()
    {
        var a = FullscreenOptimizationsAdvisor.Advise(fsoDisabled: false, symptomReported: false);
        Assert.Equal(FullscreenOptimizationsVerdict.EnabledNoSymptomKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Enabled_with_symptom_suggests_targeted_disable()
    {
        var a = FullscreenOptimizationsAdvisor.Advise(fsoDisabled: false, symptomReported: true);
        Assert.Equal(FullscreenOptimizationsVerdict.EnabledWithSymptomTryDisabling, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Disabled_with_persisting_symptom_suggests_reenabling()
    {
        var a = FullscreenOptimizationsAdvisor.Advise(fsoDisabled: true, symptomReported: true);
        Assert.Equal(FullscreenOptimizationsVerdict.DisabledSymptomPersistsReconsider, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Disabled_without_symptom_is_placebo_suggests_reenabling()
    {
        var a = FullscreenOptimizationsAdvisor.Advise(fsoDisabled: true, symptomReported: false);
        Assert.Equal(FullscreenOptimizationsVerdict.DisabledNoSymptomPlacebo, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("placebo", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var disabled in new[] { true, false })
            foreach (var symptom in new[] { true, false })
            {
                var advice = FullscreenOptimizationsAdvisor.Advise(disabled, symptom).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
