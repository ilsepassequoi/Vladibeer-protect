using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class PowerModeSliderAdvisorTests
{
    [Fact]
    public void Slider_absent_nothing_to_do()
    {
        var a = PowerModeSliderAdvisor.Advise(sliderAvailable: false, WindowsPowerMode.Balanced, onAcPower: true, isLaptop: true);
        Assert.Equal(PowerModeSliderVerdict.SliderNotAvailableNothingHere, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Ac_best_performance_is_fine()
    {
        var a = PowerModeSliderAdvisor.Advise(true, WindowsPowerMode.BestPerformance, onAcPower: true, isLaptop: false);
        Assert.Equal(PowerModeSliderVerdict.AcBestPerformanceFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(WindowsPowerMode.Balanced)]
    [InlineData(WindowsPowerMode.BestPowerEfficiency)]
    public void Ac_not_maxed_suggests_best_performance(WindowsPowerMode setting)
    {
        var a = PowerModeSliderAdvisor.Advise(true, setting, onAcPower: true, isLaptop: true);
        Assert.Equal(PowerModeSliderVerdict.AcConsiderBestPerformance, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Battery_best_performance_drains()
    {
        var a = PowerModeSliderAdvisor.Advise(true, WindowsPowerMode.BestPerformance, onAcPower: false, isLaptop: true);
        Assert.Equal(PowerModeSliderVerdict.BatteryBestPerformanceDrains, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(WindowsPowerMode.Balanced)]
    [InlineData(WindowsPowerMode.BestPowerEfficiency)]
    public void Battery_efficiency_is_appropriate(WindowsPowerMode setting)
    {
        var a = PowerModeSliderAdvisor.Advise(true, setting, onAcPower: false, isLaptop: true);
        Assert.Equal(PowerModeSliderVerdict.BatteryEfficiencyAppropriate, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Laptop_and_desktop_wording_differ_on_ac()
    {
        var laptop = PowerModeSliderAdvisor.Advise(true, WindowsPowerMode.BestPerformance, true, isLaptop: true);
        var desktop = PowerModeSliderAdvisor.Advise(true, WindowsPowerMode.BestPerformance, true, isLaptop: false);
        Assert.Contains("portable", laptop.Advice);
        Assert.Contains("poste fixe", desktop.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var slider in new[] { true, false })
            foreach (WindowsPowerMode setting in System.Enum.GetValues(typeof(WindowsPowerMode)))
                foreach (var ac in new[] { true, false })
                    foreach (var laptop in new[] { true, false })
                    {
                        var advice = PowerModeSliderAdvisor.Advise(slider, setting, ac, laptop).Advice;
                        Assert.False(string.IsNullOrWhiteSpace(advice));
                        Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                    }
    }
}
