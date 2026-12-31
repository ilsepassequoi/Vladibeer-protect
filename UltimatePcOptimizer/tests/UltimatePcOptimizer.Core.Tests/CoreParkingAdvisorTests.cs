using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class CoreParkingAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Default_parking_is_left_to_windows(bool onBattery)
    {
        var a = CoreParkingAdvisor.Advise(coreParkingDisabledGlobally: false, onBattery: onBattery);
        Assert.Equal(CoreParkingVerdict.DefaultManagedByWindows, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("placebo", a.Advice);
    }

    [Fact]
    public void Disabled_on_ac_is_a_harmless_placebo_not_flagged()
    {
        var a = CoreParkingAdvisor.Advise(coreParkingDisabledGlobally: true, onBattery: false);
        Assert.Equal(CoreParkingVerdict.DisabledPlaceboOnAc, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("sans enjeu", a.Advice);
    }

    [Fact]
    public void Disabled_on_battery_should_be_restored()
    {
        var a = CoreParkingAdvisor.Advise(coreParkingDisabledGlobally: true, onBattery: true);
        Assert.Equal(CoreParkingVerdict.DisabledReconsiderOnBattery, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("autonomie", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_states()
    {
        foreach (var disabled in new[] { true, false })
            foreach (var onBattery in new[] { true, false })
            {
                var advice = CoreParkingAdvisor.Advise(disabled, onBattery).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
