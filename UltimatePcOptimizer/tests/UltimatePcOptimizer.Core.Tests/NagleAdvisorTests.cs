using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class NagleAdvisorTests
{
    [Fact]
    public void Already_disabled_suggests_no_change_whatever_the_scenario()
    {
        var a = NagleAdvisor.Advise(nagleAlreadyDisabled: true, UsageScenario.Competitive);
        Assert.Equal(NagleRecommendation.AlreadyDisabled, a.Recommendation);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Mixed)]
    public void Latency_sensitive_scenarios_consider_disabling(UsageScenario scenario)
    {
        var a = NagleAdvisor.Advise(nagleAlreadyDisabled: false, scenario);
        Assert.Equal(NagleRecommendation.ConsiderDisabling, a.Recommendation);
        Assert.True(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Streaming)]
    public void Other_scenarios_are_optional_and_game_dependent(UsageScenario scenario)
    {
        var a = NagleAdvisor.Advise(nagleAlreadyDisabled: false, scenario);
        Assert.Equal(NagleRecommendation.OptionalGameDependent, a.Recommendation);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Advice_is_honest_about_uncertainty_and_reversibility()
    {
        var a = NagleAdvisor.Advise(nagleAlreadyDisabled: false, UsageScenario.Competitive);
        Assert.Contains("À tester", a.Advice);
        Assert.Contains("réversible", a.Advice);
    }

    [Fact]
    public void Never_promises_fps()
    {
        foreach (var s in new[] { UsageScenario.General, UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.Mixed })
        {
            var disabled = NagleAdvisor.Advise(true, s);
            var enabled = NagleAdvisor.Advise(false, s);
            Assert.DoesNotContain("gain de FPS", disabled.Advice);
            // The enabled-state advice explicitly denies an FPS effect rather than claiming one.
            Assert.DoesNotMatch(@"\+?\s*\d+\s*%?\s*fps", enabled.Advice.ToLowerInvariant());
        }
    }

    [Fact]
    public void Echoes_scenario_in_result()
    {
        var a = NagleAdvisor.Advise(false, UsageScenario.Mixed);
        Assert.Equal(UsageScenario.Mixed, a.Scenario);
    }
}
