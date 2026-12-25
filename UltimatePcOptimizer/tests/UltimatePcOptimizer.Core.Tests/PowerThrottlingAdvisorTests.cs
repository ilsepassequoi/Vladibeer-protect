using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class PowerThrottlingAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Enabled_default_is_left_alone_whatever_the_power_source(bool onBattery)
    {
        var a = PowerThrottlingAdvisor.Advise(powerThrottlingGloballyDisabled: false, onBattery: onBattery);
        Assert.Equal(PowerThrottlingVerdict.DefaultLeaveEnabled, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("placebo", a.Advice);
    }

    [Fact]
    public void Disabled_on_battery_should_be_re_enabled()
    {
        var a = PowerThrottlingAdvisor.Advise(powerThrottlingGloballyDisabled: true, onBattery: true);
        Assert.Equal(PowerThrottlingVerdict.GloballyDisabledReconsiderOnBattery, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("autonomie", a.Advice);
    }

    [Fact]
    public void Disabled_on_ac_is_a_placebo_to_reconsider()
    {
        var a = PowerThrottlingAdvisor.Advise(powerThrottlingGloballyDisabled: true, onBattery: false);
        Assert.Equal(PowerThrottlingVerdict.GloballyDisabledPlaceboReconsider, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("premier plan n'était pas concerné", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_states()
    {
        foreach (var disabled in new[] { true, false })
            foreach (var onBattery in new[] { true, false })
            {
                var advice = PowerThrottlingAdvisor.Advise(disabled, onBattery).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
