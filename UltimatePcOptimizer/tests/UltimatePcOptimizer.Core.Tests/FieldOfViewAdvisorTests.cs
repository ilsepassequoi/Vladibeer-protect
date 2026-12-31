using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class FieldOfViewAdvisorTests
{
    [Fact]
    public void Distortion_or_sickness_lowers_for_comfort()
    {
        var a = FieldOfViewAdvisor.Advise(
            UsageScenario.Competitive, distortionOrMotionSicknessBothers: true, severelyPerformanceLimited: false);
        Assert.Equal(FieldOfViewVerdict.LowerForComfort, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Comfort_wins_over_performance_and_competitive()
    {
        // Même sévèrement limité et en compétition, la gêne de confort prime.
        var a = FieldOfViewAdvisor.Advise(
            UsageScenario.Competitive, distortionOrMotionSicknessBothers: true, severelyPerformanceLimited: true);
        Assert.Equal(FieldOfViewVerdict.LowerForComfort, a.Verdict);
    }

    [Fact]
    public void Severely_limited_is_weak_lever_last_resort()
    {
        var a = FieldOfViewAdvisor.Advise(
            UsageScenario.General, distortionOrMotionSicknessBothers: false, severelyPerformanceLimited: true);
        Assert.Equal(FieldOfViewVerdict.LowerableTinyGainLastResort, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Competitive_raises_for_awareness_as_preference()
    {
        var a = FieldOfViewAdvisor.Advise(
            UsageScenario.Competitive, distortionOrMotionSicknessBothers: false, severelyPerformanceLimited: false);
        Assert.Equal(FieldOfViewVerdict.RaiseForAwarenessPreference, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Streaming)]
    [InlineData(UsageScenario.Mixed)]
    public void Non_competitive_unlimited_is_preference(UsageScenario scenario)
    {
        var a = FieldOfViewAdvisor.Advise(
            scenario, distortionOrMotionSicknessBothers: false, severelyPerformanceLimited: false);
        Assert.Equal(FieldOfViewVerdict.PreferenceNoPerfLever, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Only_suggests_change_for_comfort_and_never_promises_fps()
    {
        foreach (UsageScenario scenario in System.Enum.GetValues(typeof(UsageScenario)))
            foreach (var bothers in new[] { true, false })
                foreach (var limited in new[] { true, false })
                {
                    var a = FieldOfViewAdvisor.Advise(scenario, bothers, limited);
                    Assert.Equal(bothers, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
