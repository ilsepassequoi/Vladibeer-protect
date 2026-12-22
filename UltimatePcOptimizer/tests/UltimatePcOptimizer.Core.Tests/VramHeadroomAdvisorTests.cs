using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class VramHeadroomAdvisorTests
{
    [Fact]
    public void Low_usage_is_comfortable()
    {
        // 4 GB used on a 16 GB card → 25 % usage.
        var r = VramHeadroomAdvisor.Advise(totalVramMb: 16384, usedVramMb: 4096);
        Assert.Equal(VramHeadroom.Comfortable, r.Verdict);
    }

    [Fact]
    public void Between_comfortable_and_tight_ceilings_is_tight()
    {
        // 7 GB used on an 8 GB card → ~85 %, above 80 % but at/below 92 %.
        var r = VramHeadroomAdvisor.Advise(totalVramMb: 8192, usedVramMb: 7000);
        Assert.Equal(VramHeadroom.Tight, r.Verdict);
    }

    [Fact]
    public void Above_tight_ceiling_is_insufficient()
    {
        // 7.9 GB used on an 8 GB card → ~96 %, above 92 %.
        var r = VramHeadroomAdvisor.Advise(totalVramMb: 8192, usedVramMb: 7900);
        Assert.Equal(VramHeadroom.Insufficient, r.Verdict);
    }

    [Fact]
    public void Comfortable_ceiling_boundary_is_comfortable_not_tight()
    {
        // Exactly 80 % usage falls in Comfortable (<= ComfortableMaxRatio), not Tight.
        double used = 8192 * VramHeadroomAdvisor.ComfortableMaxRatio;
        var r = VramHeadroomAdvisor.Advise(totalVramMb: 8192, usedVramMb: used);
        Assert.Equal(VramHeadroom.Comfortable, r.Verdict);
    }

    [Fact]
    public void Just_above_comfortable_ceiling_is_tight()
    {
        double used = 8192 * VramHeadroomAdvisor.ComfortableMaxRatio + 1;
        var r = VramHeadroomAdvisor.Advise(totalVramMb: 8192, usedVramMb: used);
        Assert.Equal(VramHeadroom.Tight, r.Verdict);
    }

    [Fact]
    public void Tight_ceiling_boundary_is_tight_not_insufficient()
    {
        // Exactly 92 % usage falls in Tight (<= TightMaxRatio), not Insufficient.
        double used = 8192 * VramHeadroomAdvisor.TightMaxRatio;
        var r = VramHeadroomAdvisor.Advise(totalVramMb: 8192, usedVramMb: used);
        Assert.Equal(VramHeadroom.Tight, r.Verdict);
    }

    [Fact]
    public void Just_above_tight_ceiling_is_insufficient()
    {
        double used = 8192 * VramHeadroomAdvisor.TightMaxRatio + 1;
        var r = VramHeadroomAdvisor.Advise(totalVramMb: 8192, usedVramMb: used);
        Assert.Equal(VramHeadroom.Insufficient, r.Verdict);
    }

    [Fact]
    public void Usage_ratio_is_used_over_total()
    {
        var r = VramHeadroomAdvisor.Advise(totalVramMb: 10000, usedVramMb: 6000);
        Assert.Equal(0.60, r.UsageRatio, 6);
    }

    [Fact]
    public void Free_is_total_minus_used()
    {
        var r = VramHeadroomAdvisor.Advise(totalVramMb: 8192, usedVramMb: 5000);
        Assert.Equal(3192, r.FreeVramMb, 6);
    }

    [Fact]
    public void Recommended_max_usage_is_comfortable_fraction_of_total()
    {
        var r = VramHeadroomAdvisor.Advise(totalVramMb: 8192, usedVramMb: 1000);
        // 80 % of 8192 = 6553.6, rounded to 6554.
        Assert.Equal(6554, r.RecommendedMaxUsageMb, 6);
    }

    [Fact]
    public void Used_exceeding_total_is_insufficient_with_negative_free()
    {
        // The driver is already spilling to system RAM: ratio > 1.
        var r = VramHeadroomAdvisor.Advise(totalVramMb: 6144, usedVramMb: 6500);
        Assert.Equal(VramHeadroom.Insufficient, r.Verdict);
        Assert.True(r.UsageRatio > 1.0);
        Assert.Equal(-356, r.FreeVramMb, 6);
    }

    [Fact]
    public void Zero_usage_is_comfortable_with_full_headroom()
    {
        var r = VramHeadroomAdvisor.Advise(totalVramMb: 8192, usedVramMb: 0);
        Assert.Equal(VramHeadroom.Comfortable, r.Verdict);
        Assert.Equal(8192, r.FreeVramMb, 6);
        Assert.Equal(0.0, r.UsageRatio, 6);
    }

    [Fact]
    public void Verdict_carries_an_honest_guided_note()
    {
        var r = VramHeadroomAdvisor.Advise(totalVramMb: 8192, usedVramMb: 7900);
        Assert.False(string.IsNullOrWhiteSpace(r.Note));
        // Honest framing (fiche 00): guided, no FPS promise.
        Assert.Contains("guidé", r.Note);
        Assert.DoesNotContain("FPS", r.Note);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-8192)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Nonpositive_or_nonfinite_total_throws(double total)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => VramHeadroomAdvisor.Advise(total, 1000));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Negative_or_nonfinite_used_throws(double used)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => VramHeadroomAdvisor.Advise(8192, used));
    }
}
