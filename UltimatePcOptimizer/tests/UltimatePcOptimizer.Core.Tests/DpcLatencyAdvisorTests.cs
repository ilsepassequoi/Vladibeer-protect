using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class DpcLatencyAdvisorTests
{
    [Theory]
    [InlineData(120, DpcLatencyVerdict.Good)]
    [InlineData(499, DpcLatencyVerdict.Good)]
    [InlineData(500, DpcLatencyVerdict.Acceptable)]
    [InlineData(999, DpcLatencyVerdict.Acceptable)]
    [InlineData(1000, DpcLatencyVerdict.Elevated)]
    [InlineData(1999, DpcLatencyVerdict.Elevated)]
    [InlineData(2000, DpcLatencyVerdict.Problematic)]
    [InlineData(8500, DpcLatencyVerdict.Problematic)]
    public void Bands_match_documented_thresholds(double us, DpcLatencyVerdict expected)
        => Assert.Equal(expected, DpcLatencyAdvisor.Assess(us).Verdict);

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Invalid_measure_is_unknown(double us)
        => Assert.Equal(DpcLatencyVerdict.Unknown, DpcLatencyAdvisor.Assess(us).Verdict);

    [Fact]
    public void Reports_the_measured_value()
        => Assert.Equal(1234, DpcLatencyAdvisor.Assess(1234).MaxLatencyMicroseconds);

    [Fact]
    public void Problematic_advice_points_at_drivers_not_the_app()
    {
        var a = DpcLatencyAdvisor.Assess(5000);
        Assert.Contains("pilote", a.Advice);
        Assert.Contains("ne modifie aucun pilote", a.Advice);
    }

    [Theory]
    [InlineData(120)]
    [InlineData(700)]
    [InlineData(1500)]
    [InlineData(5000)]
    [InlineData(0)]
    public void Never_promises_fps(double us)
    {
        var a = DpcLatencyAdvisor.Assess(us);
        Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), a.Advice);
        Assert.False(string.IsNullOrWhiteSpace(a.Advice));
    }
}
