using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class DisplayOutputPortAdvisorTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void Laptop_defers_to_mux_or_preference(bool dgpu, bool integratedDriving)
    {
        var a = DisplayOutputPortAdvisor.Advise(isLaptop: true, discreteGpuPresent: dgpu, activeDisplayAdapterIsIntegrated: integratedDriving);
        Assert.Equal(DisplayOutputPortVerdict.LaptopDeferToMux, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Desktop_without_discrete_gpu_is_nothing_to_do()
    {
        var a = DisplayOutputPortAdvisor.Advise(isLaptop: false, discreteGpuPresent: false, activeDisplayAdapterIsIntegrated: true);
        Assert.Equal(DisplayOutputPortVerdict.NoDiscreteGpuNothingToDo, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Desktop_dgpu_driving_display_is_correct()
    {
        var a = DisplayOutputPortAdvisor.Advise(isLaptop: false, discreteGpuPresent: true, activeDisplayAdapterIsIntegrated: false);
        Assert.Equal(DisplayOutputPortVerdict.DiscreteGpuDrivingDisplayCorrect, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Desktop_dgpu_present_but_integrated_driving_suggests_reconnect()
    {
        var a = DisplayOutputPortAdvisor.Advise(isLaptop: false, discreteGpuPresent: true, activeDisplayAdapterIsIntegrated: true);
        Assert.Equal(DisplayOutputPortVerdict.DiscreteGpuButIntegratedDrivingReconnect, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("carte mère", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var laptop in new[] { true, false })
            foreach (var dgpu in new[] { true, false })
                foreach (var integrated in new[] { true, false })
                {
                    var advice = DisplayOutputPortAdvisor.Advise(laptop, dgpu, integrated).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
