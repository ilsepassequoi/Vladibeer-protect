using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class PowerSourceAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Desktop_is_not_applicable_whatever_the_reported_source(bool onBattery)
    {
        var a = PowerSourceAdvisor.Advise(isLaptop: false, onBattery);
        Assert.Equal(PowerSourceVerdict.DesktopNotApplicable, a.Verdict);
        Assert.False(a.IsLaptop);
    }

    [Fact]
    public void Laptop_plugged_in_is_optimal()
    {
        var a = PowerSourceAdvisor.Advise(isLaptop: true, onBattery: false);
        Assert.Equal(PowerSourceVerdict.PluggedInOptimal, a.Verdict);
        Assert.True(a.IsLaptop);
        Assert.False(a.OnBattery);
    }

    [Fact]
    public void Laptop_on_battery_recommends_plugging_in()
    {
        var a = PowerSourceAdvisor.Advise(isLaptop: true, onBattery: true);
        Assert.Equal(PowerSourceVerdict.OnBatteryPlugInRecommended, a.Verdict);
        Assert.True(a.OnBattery);
        Assert.Contains("secteur", a.Advice);
        Assert.Contains("brident", a.Advice);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void Never_promises_fps(bool isLaptop, bool onBattery)
    {
        var a = PowerSourceAdvisor.Advise(isLaptop, onBattery);
        // Dogfood the shared honesty guard.
        Assert.False(FpsClaimDetector.ContainsClaim(a.Advice));
    }
}
