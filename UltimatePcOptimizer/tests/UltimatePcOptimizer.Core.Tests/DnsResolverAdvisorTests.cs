using System;
using System.Collections.Generic;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class DnsResolverAdvisorTests
{
    private static DnsResult Ok(double ms) => new("example.com", true, ms, 2);
    private static DnsResult Fail() => new("example.com", false, 0, 0);

    [Fact]
    public void No_checks_is_unknown()
    {
        var a = DnsResolverAdvisor.Assess(new List<DnsResult>());
        Assert.Equal(DnsHealth.Unknown, a.Health);
        Assert.Equal(0, a.Checked);
    }

    [Fact]
    public void Fast_resolutions_are_fast()
    {
        var a = DnsResolverAdvisor.Assess(new[] { Ok(8), Ok(12), Ok(10) });
        Assert.Equal(DnsHealth.Fast, a.Health);
        Assert.Equal(3, a.Checked);
        Assert.Equal(0, a.Failed);
        Assert.Equal(10, a.MedianMs);
    }

    [Fact]
    public void Mid_range_is_acceptable()
    {
        var a = DnsResolverAdvisor.Assess(new[] { Ok(30), Ok(40), Ok(35) });
        Assert.Equal(DnsHealth.Acceptable, a.Health);
    }

    [Fact]
    public void High_median_is_slow()
    {
        var a = DnsResolverAdvisor.Assess(new[] { Ok(80), Ok(120), Ok(100) });
        Assert.Equal(DnsHealth.Slow, a.Health);
        Assert.Contains("matchmaking", a.Guidance, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void All_failed_is_failing()
    {
        var a = DnsResolverAdvisor.Assess(new[] { Fail(), Fail() });
        Assert.Equal(DnsHealth.Failing, a.Health);
        Assert.Equal(2, a.Failed);
    }

    [Fact]
    public void Majority_failed_is_failing_even_if_the_rest_are_fast()
    {
        var a = DnsResolverAdvisor.Assess(new[] { Fail(), Fail(), Ok(5) });
        Assert.Equal(DnsHealth.Failing, a.Health);
    }

    [Fact]
    public void Intermittent_failure_with_fast_rest_is_at_least_slow_and_noted()
    {
        var a = DnsResolverAdvisor.Assess(new[] { Ok(5), Ok(8), Ok(6), Fail() }); // 1/4 échec < 50 %
        Assert.Equal(DnsHealth.Slow, a.Health);
        Assert.Equal(1, a.Failed);
        Assert.Contains("intermittence", a.Guidance, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Worst_axis_dominates_slow_latency_beats_clean_reliability()
    {
        var a = DnsResolverAdvisor.Assess(new[] { Ok(200), Ok(220) }); // aucun échec mais lent
        Assert.Equal(DnsHealth.Slow, a.Health);
    }

    [Fact]
    public void Median_of_even_count_averages_the_middle_two()
    {
        var a = DnsResolverAdvisor.Assess(new[] { Ok(10), Ok(20), Ok(30), Ok(40) });
        Assert.Equal(25, a.MedianMs);
    }

    [Theory]
    [InlineData(8)]
    [InlineData(40)]
    [InlineData(150)]
    public void Never_promises_fps(double ms)
    {
        var a = DnsResolverAdvisor.Assess(new[] { Ok(ms) });
        Assert.False(FpsClaimDetector.ContainsClaim(a.Guidance), a.Guidance);
        Assert.False(string.IsNullOrWhiteSpace(a.Guidance));
    }

    [Fact]
    public void Failing_guidance_never_promises_fps()
    {
        var a = DnsResolverAdvisor.Assess(new[] { Fail() });
        Assert.False(FpsClaimDetector.ContainsClaim(a.Guidance), a.Guidance);
    }

    [Fact]
    public void Null_throws()
        => Assert.Throws<ArgumentNullException>(() => DnsResolverAdvisor.Assess(null!));
}
