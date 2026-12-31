using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class DisplayScalingModeAdvisorTests
{
    [Theory]
    [InlineData(DisplayScalingMode.AspectRatio)]
    [InlineData(DisplayScalingMode.FullScreenStretch)]
    [InlineData(DisplayScalingMode.NoScalingCentered)]
    public void Native_resolution_makes_mode_irrelevant(DisplayScalingMode mode)
    {
        var a = DisplayScalingModeAdvisor.Advise(atNativeResolution: true, mode, UsageScenario.Competitive);
        Assert.Equal(DisplayScalingModeVerdict.NativeNoScalingActive, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Aspect_ratio_non_native_is_correct_geometry()
    {
        var a = DisplayScalingModeAdvisor.Advise(false, DisplayScalingMode.AspectRatio, UsageScenario.General);
        Assert.Equal(DisplayScalingModeVerdict.AspectRatioCorrectGeometry, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void No_scaling_centered_is_deliberate()
    {
        var a = DisplayScalingModeAdvisor.Advise(false, DisplayScalingMode.NoScalingCentered, UsageScenario.General);
        Assert.Equal(DisplayScalingModeVerdict.NoScalingCenteredDeliberate, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Mixed)]
    public void Stretched_in_competitive_is_a_preference(UsageScenario scenario)
    {
        var a = DisplayScalingModeAdvisor.Advise(false, DisplayScalingMode.FullScreenStretch, scenario);
        Assert.Equal(DisplayScalingModeVerdict.StretchedCompetitivePreference, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Streaming)]
    public void Stretched_outside_competition_distorts_and_suggests_change(UsageScenario scenario)
    {
        var a = DisplayScalingModeAdvisor.Advise(false, DisplayScalingMode.FullScreenStretch, scenario);
        Assert.Equal(DisplayScalingModeVerdict.StretchedNonCompetitiveDistorts, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Scenario_is_echoed_back()
    {
        var a = DisplayScalingModeAdvisor.Advise(true, DisplayScalingMode.AspectRatio, UsageScenario.Streaming);
        Assert.Equal(UsageScenario.Streaming, a.Scenario);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var native in new[] { true, false })
            foreach (var mode in new[] { DisplayScalingMode.AspectRatio, DisplayScalingMode.FullScreenStretch,
                         DisplayScalingMode.NoScalingCentered })
                foreach (var scenario in new[] { UsageScenario.General, UsageScenario.Competitive,
                             UsageScenario.Streaming, UsageScenario.Mixed })
                {
                    var advice = DisplayScalingModeAdvisor.Advise(native, mode, scenario).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
