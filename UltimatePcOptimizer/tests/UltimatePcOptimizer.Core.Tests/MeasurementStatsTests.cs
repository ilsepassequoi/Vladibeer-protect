using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MeasurementStatsTests
{
    [Fact]
    public void Constant_values_have_zero_dispersion_and_are_stable()
    {
        var s = MeasurementStats.From(new[] { 15.0, 15.0, 15.0, 15.0 });
        Assert.Equal(15, s.Mean);
        Assert.Equal(0, s.StdDev);
        Assert.True(s.IsStable());
    }

    [Fact]
    public void High_dispersion_is_unstable()
    {
        var s = MeasurementStats.From(new[] { 10.0, 60.0, 10.0, 60.0 });
        Assert.True(s.CoefficientOfVariation > 0.5);
        Assert.False(s.IsStable());
    }

    [Fact]
    public void Single_or_empty_sample_is_stable_by_default()
    {
        Assert.True(MeasurementStats.From(new[] { 42.0 }).IsStable());
        Assert.True(MeasurementStats.From(System.Array.Empty<double>()).IsStable());
    }

    [Fact]
    public void Network_flags_unstable_target()
    {
        var jittery = new PingResult("1.1.1.1", 4, 4, new List<double> { 10, 60, 10, 60 });
        var diag = new NetworkDiagnostics(System.DateTimeOffset.UnixEpoch, "m",
            new[] { jittery }, System.Array.Empty<DnsResult>());
        var findings = NetworkAuditService.BuildFindings(diag);
        Assert.Contains(findings, f => f.Id.StartsWith("NET.UNSTABLE"));
    }

    [Fact]
    public void Network_does_not_flag_stable_target()
    {
        var stable = new PingResult("1.1.1.1", 5, 5, Enumerable.Repeat(15.0, 5).ToList());
        var diag = new NetworkDiagnostics(System.DateTimeOffset.UnixEpoch, "m",
            new[] { stable }, System.Array.Empty<DnsResult>());
        Assert.DoesNotContain(NetworkAuditService.BuildFindings(diag), f => f.Id.StartsWith("NET.UNSTABLE"));
    }
}
