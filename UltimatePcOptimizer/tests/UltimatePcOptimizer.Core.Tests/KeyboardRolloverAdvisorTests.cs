using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class KeyboardRolloverAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Nkro_enabled_is_optimal(bool ghosting)
    {
        var a = KeyboardRolloverAdvisor.Advise(KeyboardRolloverCapability.Nkro, antiGhostingEnabled: true, ghostingObserved: ghosting);
        Assert.Equal(KeyboardRolloverVerdict.NkroEnabledOptimal, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Nkro_available_but_off_suggests_enabling()
    {
        var a = KeyboardRolloverAdvisor.Advise(KeyboardRolloverCapability.Nkro, antiGhostingEnabled: false, ghostingObserved: false);
        Assert.Equal(KeyboardRolloverVerdict.NkroAvailableButOffEnable, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void Six_key_rollover_is_adequate(bool enabled, bool ghosting)
    {
        var a = KeyboardRolloverAdvisor.Advise(KeyboardRolloverCapability.SixKeyRollover, enabled, ghosting);
        Assert.Equal(KeyboardRolloverVerdict.SixKroAdequate, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Limited_without_symptom_is_informational()
    {
        var a = KeyboardRolloverAdvisor.Advise(KeyboardRolloverCapability.Limited, antiGhostingEnabled: false, ghostingObserved: false);
        Assert.Equal(KeyboardRolloverVerdict.LimitedNoSymptomAware, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Limited_with_ghosting_suggests_upgrade()
    {
        var a = KeyboardRolloverAdvisor.Advise(KeyboardRolloverCapability.Limited, antiGhostingEnabled: false, ghostingObserved: true);
        Assert.Equal(KeyboardRolloverVerdict.LimitedWithGhostingUpgrade, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("MATÉRIELLE", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var cap in new[] { KeyboardRolloverCapability.Nkro, KeyboardRolloverCapability.SixKeyRollover,
                     KeyboardRolloverCapability.Limited })
            foreach (var enabled in new[] { true, false })
                foreach (var ghosting in new[] { true, false })
                {
                    var advice = KeyboardRolloverAdvisor.Advise(cap, enabled, ghosting).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
