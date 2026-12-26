using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class WindowsVisualEffectsAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Best_performance_is_a_preference_no_fps_gain(bool lowEnd)
    {
        var a = WindowsVisualEffectsAdvisor.Advise(VisualEffectsSetting.BestPerformance, lowEnd);
        Assert.Equal(VisualEffectsVerdict.MinimizedPreferenceNoFpsGain, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(VisualEffectsSetting.BestAppearance)]
    [InlineData(VisualEffectsSetting.Balanced)]
    public void Appearance_on_dedicated_gpu_has_no_fps_impact(VisualEffectsSetting setting)
    {
        var a = WindowsVisualEffectsAdvisor.Advise(setting, lowEndIntegratedGpu: false);
        Assert.Equal(VisualEffectsVerdict.AppearanceOnDedicatedNoFpsImpact, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(VisualEffectsSetting.BestAppearance)]
    [InlineData(VisualEffectsSetting.Balanced)]
    public void Appearance_on_low_end_integrated_is_desktop_only(VisualEffectsSetting setting)
    {
        var a = WindowsVisualEffectsAdvisor.Advise(setting, lowEndIntegratedGpu: true);
        Assert.Equal(VisualEffectsVerdict.AppearanceOnLowEndDesktopOnly, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_suggests_a_change_for_performance()
    {
        foreach (var setting in new[] { VisualEffectsSetting.BestAppearance, VisualEffectsSetting.Balanced, VisualEffectsSetting.BestPerformance })
            foreach (var lowEnd in new[] { true, false })
                Assert.False(WindowsVisualEffectsAdvisor.Advise(setting, lowEnd).ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var setting in new[] { VisualEffectsSetting.BestAppearance, VisualEffectsSetting.Balanced, VisualEffectsSetting.BestPerformance })
            foreach (var lowEnd in new[] { true, false })
            {
                var advice = WindowsVisualEffectsAdvisor.Advise(setting, lowEnd).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
