using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class PointerPrecisionAdvisorTests
{
    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Mixed)]
    public void Enabled_in_aim_focused_profiles_recommends_disabling(UsageScenario scenario)
    {
        var a = PointerPrecisionAdvisor.Advise(enhancePointerPrecisionEnabled: true, scenario);
        Assert.Equal(PointerPrecisionVerdict.DisableRecommended, a.Verdict);
        Assert.True(a.CurrentlyEnabled);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Streaming)]
    public void Enabled_in_other_profiles_is_a_personal_preference(UsageScenario scenario)
    {
        var a = PointerPrecisionAdvisor.Advise(enhancePointerPrecisionEnabled: true, scenario);
        Assert.Equal(PointerPrecisionVerdict.OptionalPreference, a.Verdict);
    }

    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Streaming)]
    [InlineData(UsageScenario.Mixed)]
    public void Already_disabled_is_optimal_in_every_profile(UsageScenario scenario)
    {
        var a = PointerPrecisionAdvisor.Advise(enhancePointerPrecisionEnabled: false, scenario);
        Assert.Equal(PointerPrecisionVerdict.AlreadyDisabled, a.Verdict);
        Assert.False(a.CurrentlyEnabled);
    }

    [Theory]
    [InlineData(true, UsageScenario.Competitive)]
    [InlineData(true, UsageScenario.General)]
    [InlineData(false, UsageScenario.Mixed)]
    public void Never_promises_fps(bool enabled, UsageScenario scenario)
    {
        var a = PointerPrecisionAdvisor.Advise(enabled, scenario);
        Assert.DoesNotMatch(@"\+?\s*\d+\s*%?\s*fps", a.Advice.ToLowerInvariant());
    }

    [Fact]
    public void Disable_recommendation_frames_aim_not_fps()
    {
        var a = PointerPrecisionAdvisor.Advise(true, UsageScenario.Competitive);
        Assert.Contains("mémoire musculaire", a.Advice);
        Assert.Contains("réversible", a.Advice);
    }
}
