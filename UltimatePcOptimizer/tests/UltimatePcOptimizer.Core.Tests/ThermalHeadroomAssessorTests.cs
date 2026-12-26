using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ThermalHeadroomAssessorTests
{
    [Fact]
    public void Far_below_throttle_is_cool()
    {
        var r = ThermalHeadroomAssessor.Assess(currentTempC: 60, throttleTempC: 100);
        Assert.Equal(ThermalHeadroom.Cool, r.Verdict);
    }

    [Fact]
    public void Within_warm_margin_is_warm()
    {
        // 88 °C with a 100 °C limit → 12 °C headroom, inside the 15 °C warm band.
        var r = ThermalHeadroomAssessor.Assess(currentTempC: 88, throttleTempC: 100);
        Assert.Equal(ThermalHeadroom.Warm, r.Verdict);
    }

    [Fact]
    public void Within_hot_margin_is_hot()
    {
        // GPU at 85 °C with an 88 °C limit → 3 °C headroom, inside the 5 °C hot band.
        var r = ThermalHeadroomAssessor.Assess(currentTempC: 85, throttleTempC: 88);
        Assert.Equal(ThermalHeadroom.Hot, r.Verdict);
    }

    [Fact]
    public void At_or_above_throttle_is_throttling()
    {
        Assert.Equal(ThermalHeadroom.Throttling, ThermalHeadroomAssessor.Assess(100, 100).Verdict);
        Assert.Equal(ThermalHeadroom.Throttling, ThermalHeadroomAssessor.Assess(103, 100).Verdict);
    }

    [Fact]
    public void Headroom_is_throttle_minus_current()
    {
        var r = ThermalHeadroomAssessor.Assess(currentTempC: 72, throttleTempC: 100);
        Assert.Equal(28, r.HeadroomC, 6);
    }

    [Fact]
    public void Warm_margin_boundary_is_warm_not_cool()
    {
        // Exactly 15 °C of headroom falls in Warm (<= WarmMarginC), not Cool.
        var r = ThermalHeadroomAssessor.Assess(currentTempC: 100 - ThermalHeadroomAssessor.WarmMarginC, throttleTempC: 100);
        Assert.Equal(ThermalHeadroom.Warm, r.Verdict);
    }

    [Fact]
    public void Hot_margin_boundary_is_hot_not_warm()
    {
        // Exactly 5 °C of headroom falls in Hot (<= HotMarginC), not Warm.
        var r = ThermalHeadroomAssessor.Assess(currentTempC: 100 - ThermalHeadroomAssessor.HotMarginC, throttleTempC: 100);
        Assert.Equal(ThermalHeadroom.Hot, r.Verdict);
    }

    [Fact]
    public void Zero_headroom_boundary_is_throttling()
    {
        var r = ThermalHeadroomAssessor.Assess(currentTempC: 100, throttleTempC: 100);
        Assert.Equal(0, r.HeadroomC, 6);
        Assert.Equal(ThermalHeadroom.Throttling, r.Verdict);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(double.NaN)]
    public void Nonpositive_throttle_throws(double throttle)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ThermalHeadroomAssessor.Assess(70, throttle));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Nonfinite_current_throws(double current)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ThermalHeadroomAssessor.Assess(current, 100));
    }
}
