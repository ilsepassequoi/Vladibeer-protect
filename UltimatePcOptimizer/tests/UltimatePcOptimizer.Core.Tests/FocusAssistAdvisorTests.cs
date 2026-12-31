using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class FocusAssistAdvisorTests
{
    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.General)]
    public void Rule_already_on_needs_no_change(UsageScenario scenario)
    {
        var a = FocusAssistAdvisor.Advise(gamePlayingRuleEnabled: true, scenario);
        Assert.Equal(FocusAssistVerdict.AlreadyOn, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Mixed)]
    [InlineData(UsageScenario.Streaming)]
    public void Rule_off_on_a_focused_profile_is_recommended(UsageScenario scenario)
    {
        var a = FocusAssistAdvisor.Advise(gamePlayingRuleEnabled: false, scenario);
        Assert.Equal(FocusAssistVerdict.EnableRecommended, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Streaming_advice_mentions_notifications_on_capture()
    {
        var a = FocusAssistAdvisor.Advise(false, UsageScenario.Streaming);
        Assert.Contains("capture", a.Advice);
    }

    [Fact]
    public void General_use_is_an_optional_preference()
    {
        var a = FocusAssistAdvisor.Advise(false, UsageScenario.General);
        Assert.Equal(FocusAssistVerdict.OptionalPreference, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Reports_the_current_rule_state()
    {
        Assert.True(FocusAssistAdvisor.Advise(true, UsageScenario.General).GameRuleEnabled);
        Assert.False(FocusAssistAdvisor.Advise(false, UsageScenario.General).GameRuleEnabled);
    }

    [Theory]
    [InlineData(true, UsageScenario.Competitive)]
    [InlineData(false, UsageScenario.Streaming)]
    [InlineData(false, UsageScenario.General)]
    [InlineData(false, UsageScenario.Mixed)]
    public void Never_promises_fps(bool ruleOn, UsageScenario scenario)
    {
        var a = FocusAssistAdvisor.Advise(ruleOn, scenario);
        Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), a.Advice);
        Assert.False(string.IsNullOrWhiteSpace(a.Advice));
    }
}
