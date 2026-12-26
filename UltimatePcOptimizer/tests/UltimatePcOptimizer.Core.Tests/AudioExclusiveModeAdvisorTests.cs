using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class AudioExclusiveModeAdvisorTests
{
    [Theory]
    [InlineData(UsageScenario.Streaming)]
    [InlineData(UsageScenario.Mixed)]
    public void Allowed_exclusive_with_a_mixing_profile_flags_a_review(UsageScenario scenario)
    {
        var a = AudioExclusiveModeAdvisor.Advise(exclusiveControlAllowed: true, scenario);
        Assert.Equal(AudioExclusiveVerdict.MixingAtRisk, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("Discord", a.Advice);
    }

    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.General)]
    public void Allowed_exclusive_without_mixing_is_the_fine_default(UsageScenario scenario)
    {
        var a = AudioExclusiveModeAdvisor.Advise(exclusiveControlAllowed: true, scenario);
        Assert.Equal(AudioExclusiveVerdict.DefaultFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.Streaming)]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Mixed)]
    public void Disabled_exclusive_is_shared_for_mixing_and_suggests_no_change(UsageScenario scenario)
    {
        var a = AudioExclusiveModeAdvisor.Advise(exclusiveControlAllowed: false, scenario);
        Assert.Equal(AudioExclusiveVerdict.SharedForMixing, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Streaming_disabled_advice_highlights_guaranteed_mixing()
    {
        var a = AudioExclusiveModeAdvisor.Advise(false, UsageScenario.Streaming);
        Assert.Contains("mixage", a.Advice);
    }

    [Fact]
    public void Reports_the_current_setting()
    {
        Assert.True(AudioExclusiveModeAdvisor.Advise(true, UsageScenario.General).ExclusiveControlAllowed);
        Assert.False(AudioExclusiveModeAdvisor.Advise(false, UsageScenario.General).ExclusiveControlAllowed);
    }

    [Theory]
    [InlineData(true, UsageScenario.Streaming)]
    [InlineData(true, UsageScenario.Competitive)]
    [InlineData(false, UsageScenario.Mixed)]
    [InlineData(false, UsageScenario.General)]
    public void Never_promises_fps(bool allowed, UsageScenario scenario)
    {
        var a = AudioExclusiveModeAdvisor.Advise(allowed, scenario);
        Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), a.Advice);
        Assert.False(string.IsNullOrWhiteSpace(a.Advice));
    }
}
