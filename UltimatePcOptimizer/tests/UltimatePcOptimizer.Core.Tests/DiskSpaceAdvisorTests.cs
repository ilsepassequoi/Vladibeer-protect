using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class DiskSpaceAdvisorTests
{
    [Fact]
    public void Plenty_of_space_is_healthy()
    {
        var a = DiskSpaceAdvisor.Advise(freeGiB: 500, totalGiB: 1000);
        Assert.Equal(DiskSpaceVerdict.Healthy, a.Verdict);
        Assert.Equal(50.0, a.FreePercent, 3);
    }

    [Fact]
    public void Low_by_percent_is_flagged_low()
    {
        // 120/1000 = 12 % : sous 15 %, mais > 25 Gio et > 5 % → Low (pas critique).
        var a = DiskSpaceAdvisor.Advise(freeGiB: 120, totalGiB: 1000);
        Assert.Equal(DiskSpaceVerdict.Low, a.Verdict);
    }

    [Fact]
    public void Low_by_absolute_even_with_high_percent()
    {
        // 24/100 = 24 % (confortable en %), mais < 25 Gio absolus → Low.
        var a = DiskSpaceAdvisor.Advise(freeGiB: 24, totalGiB: 100);
        Assert.Equal(DiskSpaceVerdict.Low, a.Verdict);
    }

    [Fact]
    public void Critical_by_percent()
    {
        // 30/1000 = 3 % → Critical.
        Assert.Equal(DiskSpaceVerdict.Critical, DiskSpaceAdvisor.Advise(30, 1000).Verdict);
    }

    [Fact]
    public void Critical_by_absolute_even_with_ok_percent()
    {
        // 8/100 = 8 % (> 5 %) mais < 10 Gio absolus → Critical.
        Assert.Equal(DiskSpaceVerdict.Critical, DiskSpaceAdvisor.Advise(8, 100).Verdict);
    }

    [Fact]
    public void Healthy_boundary_at_fifteen_percent_and_enough_absolute()
    {
        // 150/1000 = 15 % pile (le seuil est strict) et 150 Gio > 25 → Healthy.
        Assert.Equal(DiskSpaceVerdict.Healthy, DiskSpaceAdvisor.Advise(150, 1000).Verdict);
    }

    [Fact]
    public void Never_promises_fps()
    {
        foreach (var (free, total) in new[] { (8.0, 100.0), (120.0, 1000.0), (500.0, 1000.0) })
        {
            var a = DiskSpaceAdvisor.Advise(free, total);
            Assert.DoesNotMatch(@"\+?\s*\d+\s*%?\s*fps", a.Advice.ToLowerInvariant());
        }
    }

    [Theory]
    [InlineData(0, 100)]       // total ok, free 0 → critical (no throw)
    [InlineData(100, 100)]     // full free → healthy (no throw)
    public void Boundary_inputs_do_not_throw(double free, double total)
    {
        var ex = Record.Exception(() => DiskSpaceAdvisor.Advise(free, total));
        Assert.Null(ex);
    }

    [Theory]
    [InlineData(10, 0)]                         // total not positive
    [InlineData(-1, 100)]                        // negative free
    [InlineData(200, 100)]                       // free > total
    [InlineData(double.NaN, 100)]                // non-finite free
    [InlineData(10, double.PositiveInfinity)]    // non-finite total
    public void Rejects_invalid_inputs(double free, double total)
        => Assert.Throws<ArgumentOutOfRangeException>(() => DiskSpaceAdvisor.Advise(free, total));

    [Fact]
    public void Echoes_inputs_in_result()
    {
        var a = DiskSpaceAdvisor.Advise(250, 500);
        Assert.Equal(250, a.FreeGiB);
        Assert.Equal(500, a.TotalGiB);
    }
}
