using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class AdaptiveSyncAdvisorTests
{
    [Fact]
    public void Not_supported_recommends_no_change()
    {
        var a = AdaptiveSyncAdvisor.Advise(supported: false, enabled: false, UsageScenario.Competitive);
        Assert.Equal(AdaptiveSyncVerdict.NotSupported, a.Verdict);
        Assert.False(a.ChangeRecommended);
    }

    [Fact]
    public void Supported_but_disabled_recommends_enabling()
    {
        var a = AdaptiveSyncAdvisor.Advise(supported: true, enabled: false, UsageScenario.General);
        Assert.Equal(AdaptiveSyncVerdict.EnableRecommended, a.Verdict);
        Assert.True(a.ChangeRecommended);
    }

    [Fact]
    public void Already_enabled_is_optimal_with_no_change()
    {
        var a = AdaptiveSyncAdvisor.Advise(supported: true, enabled: true, UsageScenario.Streaming);
        Assert.Equal(AdaptiveSyncVerdict.AlreadyEnabled, a.Verdict);
        Assert.False(a.ChangeRecommended);
    }

    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Mixed)]
    public void Latency_focused_scenarios_mention_the_latency_pairing(UsageScenario scenario)
    {
        var a = AdaptiveSyncAdvisor.Advise(supported: true, enabled: false, scenario);
        Assert.Contains("latence reste minimale", a.Advice);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Streaming)]
    public void Other_scenarios_still_advise_the_fps_cap_pairing(UsageScenario scenario)
    {
        var a = AdaptiveSyncAdvisor.Advise(supported: true, enabled: false, scenario);
        Assert.Contains("plage VRR", a.Advice);
    }

    [Fact]
    public void Never_promises_an_fps_gain()
    {
        // Both states explicitly deny an FPS gain (different wording) and cite no FPS number.
        var enabled = AdaptiveSyncAdvisor.Advise(supported: true, enabled: true, UsageScenario.Competitive);
        Assert.Contains("n'augmente pas les FPS", enabled.Advice);
        Assert.DoesNotMatch(@"\+?\s*\d+\s*%?\s*fps", enabled.Advice.ToLowerInvariant());

        var disabled = AdaptiveSyncAdvisor.Advise(supported: true, enabled: false, UsageScenario.Competitive);
        Assert.Contains("pas un gain de FPS", disabled.Advice);
        Assert.DoesNotMatch(@"\+?\s*\d+\s*%?\s*fps", disabled.Advice.ToLowerInvariant());
    }

    [Fact]
    public void Echoes_inputs_in_result()
    {
        var a = AdaptiveSyncAdvisor.Advise(supported: true, enabled: false, UsageScenario.Mixed);
        Assert.True(a.Supported);
        Assert.False(a.Enabled);
        Assert.Equal(UsageScenario.Mixed, a.Scenario);
    }
}
