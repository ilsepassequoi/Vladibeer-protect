using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class VramHeadroomAdvisorTests
{
    [Fact]
    public void Plenty_of_vram_is_comfortable()
    {
        var a = VramHeadroomAdvisor.Advise(usedVramGib: 4, totalVramGib: 8);
        Assert.Equal(VramVerdict.Comfortable, a.Verdict);
        Assert.Equal(50.0, a.UsedPercent, 3);
        Assert.Equal(4.0, a.FreeGib, 3);
    }

    [Fact]
    public void High_usage_is_tight()
    {
        var a = VramHeadroomAdvisor.Advise(7.0, 8); // 87.5 % : entre 85 et 95
        Assert.Equal(VramVerdict.Tight, a.Verdict);
    }

    [Fact]
    public void Just_below_tight_is_comfortable()
    {
        var a = VramHeadroomAdvisor.Advise(6.6, 8); // 82.5 % : sous 85
        Assert.Equal(VramVerdict.Comfortable, a.Verdict);
    }

    [Fact]
    public void Very_high_usage_is_over()
    {
        var a = VramHeadroomAdvisor.Advise(7.9, 8); // 98.75 % : au-dessus de 95
        Assert.Equal(VramVerdict.Over, a.Verdict);
    }

    [Fact]
    public void Full_vram_is_over()
        => Assert.Equal(VramVerdict.Over, VramHeadroomAdvisor.Advise(8, 8).Verdict);

    [Fact]
    public void Never_promises_fps()
    {
        foreach (var (used, total) in new[] { (8.0, 8.0), (7.0, 8.0), (2.0, 8.0) })
        {
            var a = VramHeadroomAdvisor.Advise(used, total);
            Assert.DoesNotMatch(@"\+?\s*\d+\s*%?\s*fps", a.Advice.ToLowerInvariant());
        }
    }

    [Theory]
    [InlineData(0, 8)]   // zero used -> comfortable, no throw
    [InlineData(8, 8)]   // full -> over, no throw
    public void Boundary_inputs_do_not_throw(double used, double total)
        => Assert.Null(Record.Exception(() => VramHeadroomAdvisor.Advise(used, total)));

    [Theory]
    [InlineData(4, 0)]                         // total not positive
    [InlineData(-1, 8)]                         // negative used
    [InlineData(9, 8)]                          // used > total
    [InlineData(double.NaN, 8)]                 // non-finite used
    [InlineData(4, double.PositiveInfinity)]    // non-finite total
    public void Rejects_invalid_inputs(double used, double total)
        => Assert.Throws<ArgumentOutOfRangeException>(() => VramHeadroomAdvisor.Advise(used, total));

    [Fact]
    public void Echoes_inputs()
    {
        var a = VramHeadroomAdvisor.Advise(3, 12);
        Assert.Equal(3, a.UsedGib);
        Assert.Equal(12, a.TotalGib);
        Assert.Equal(9, a.FreeGib);
    }
}
