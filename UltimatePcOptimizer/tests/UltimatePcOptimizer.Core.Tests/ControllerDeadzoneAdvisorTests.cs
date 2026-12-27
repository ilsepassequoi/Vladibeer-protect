using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ControllerDeadzoneAdvisorTests
{
    [Fact]
    public void No_symptom_is_balanced()
    {
        var a = ControllerDeadzoneAdvisor.Advise(driftObserved: false, sluggishNearCenter: false);
        Assert.Equal(ControllerDeadzoneVerdict.BalancedNoSymptom, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Drift_only_suggests_raising_deadzone()
    {
        var a = ControllerDeadzoneAdvisor.Advise(driftObserved: true, sluggishNearCenter: false);
        Assert.Equal(ControllerDeadzoneVerdict.DriftOnly, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("augmentez", a.Advice);
    }

    [Fact]
    public void Sluggish_only_suggests_lowering_deadzone()
    {
        var a = ControllerDeadzoneAdvisor.Advise(driftObserved: false, sluggishNearCenter: true);
        Assert.Equal(ControllerDeadzoneVerdict.SluggishOnly, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("Réduisez", a.Advice);
    }

    [Fact]
    public void Both_symptoms_point_to_worn_hardware()
    {
        var a = ControllerDeadzoneAdvisor.Advise(driftObserved: true, sluggishNearCenter: true);
        Assert.Equal(ControllerDeadzoneVerdict.BothWornStickHardware, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("MATÉRIEL", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var drift in new[] { true, false })
            foreach (var sluggish in new[] { true, false })
            {
                var advice = ControllerDeadzoneAdvisor.Advise(drift, sluggish).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
