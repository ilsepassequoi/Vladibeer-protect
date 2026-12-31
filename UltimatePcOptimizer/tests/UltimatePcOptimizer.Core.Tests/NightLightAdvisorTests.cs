using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class NightLightAdvisorTests
{
    [Fact]
    public void Disabled_is_neutral()
    {
        var a = NightLightAdvisor.Advise(nightLightEnabled: false, prioritizeColorAccuracy: true);
        Assert.Equal(NightLightVerdict.DisabledNeutralColors, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Enabled_with_color_priority_suggests_schedule_or_off()
    {
        var a = NightLightAdvisor.Advise(nightLightEnabled: true, prioritizeColorAccuracy: true);
        Assert.Equal(NightLightVerdict.EnabledButColorMattersConsiderSchedule, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Enabled_for_comfort_is_fine()
    {
        var a = NightLightAdvisor.Advise(nightLightEnabled: true, prioritizeColorAccuracy: false);
        Assert.Equal(NightLightVerdict.EnabledForComfortFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Only_suggests_change_when_enabled_and_color_matters()
    {
        foreach (var enabled in new[] { true, false })
            foreach (var color in new[] { true, false })
            {
                var a = NightLightAdvisor.Advise(enabled, color);
                Assert.Equal(enabled && color, a.ChangeSuggested);
                Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
            }
    }
}
