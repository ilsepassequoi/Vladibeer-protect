using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class VramCapacityAdvisorTests
{
    private static long Gib(double g) => (long)(g * 1024d * 1024d * 1024d);

    [Theory]
    [InlineData(1920, TargetResolution.P1080)]
    [InlineData(1366, TargetResolution.P1080)]
    [InlineData(2560, TargetResolution.P1440)]
    [InlineData(3440, TargetResolution.P1440)]
    [InlineData(3840, TargetResolution.P2160)]
    [InlineData(0, TargetResolution.Unknown)]
    [InlineData(-1, TargetResolution.Unknown)]
    public void From_width_maps_to_a_tier(int widthPx, TargetResolution expected)
        => Assert.Equal(expected, VramCapacityAdvisor.FromWidth(widthPx));

    [Fact]
    public void Zero_vram_is_unknown()
        => Assert.Equal(VramCapacityVerdict.Unknown, VramCapacityAdvisor.Assess(0, TargetResolution.P1080).Verdict);

    [Fact]
    public void Unknown_resolution_is_unknown_but_reports_vram()
    {
        var a = VramCapacityAdvisor.Assess(Gib(8), TargetResolution.Unknown);
        Assert.Equal(VramCapacityVerdict.Unknown, a.Verdict);
        Assert.Equal(8.0, a.TotalVramGib);
        Assert.Contains("résolution", a.Guidance.ToLowerInvariant());
    }

    [Theory]
    [InlineData(2, VramCapacityVerdict.Tight)]
    [InlineData(4, VramCapacityVerdict.Adequate)]
    [InlineData(6, VramCapacityVerdict.Comfortable)]
    [InlineData(8, VramCapacityVerdict.Ample)]
    [InlineData(12, VramCapacityVerdict.Ample)]
    public void Thresholds_at_1080p(double gib, VramCapacityVerdict expected)
        => Assert.Equal(expected, VramCapacityAdvisor.Assess(Gib(gib), TargetResolution.P1080).Verdict);

    [Theory]
    [InlineData(4, VramCapacityVerdict.Tight)]
    [InlineData(6, VramCapacityVerdict.Adequate)]
    [InlineData(8, VramCapacityVerdict.Comfortable)]
    [InlineData(12, VramCapacityVerdict.Ample)]
    public void Needs_more_at_1440p(double gib, VramCapacityVerdict expected)
        => Assert.Equal(expected, VramCapacityAdvisor.Assess(Gib(gib), TargetResolution.P1440).Verdict);

    [Theory]
    [InlineData(6, VramCapacityVerdict.Tight)]
    [InlineData(8, VramCapacityVerdict.Adequate)]
    [InlineData(12, VramCapacityVerdict.Comfortable)]
    [InlineData(16, VramCapacityVerdict.Ample)]
    public void Needs_the_most_at_4k(double gib, VramCapacityVerdict expected)
        => Assert.Equal(expected, VramCapacityAdvisor.Assess(Gib(gib), TargetResolution.P2160).Verdict);

    [Fact]
    public void Eight_gib_is_comfortable_at_1080_but_tight_at_4k()
    {
        Assert.Equal(VramCapacityVerdict.Ample, VramCapacityAdvisor.Assess(Gib(8), TargetResolution.P1080).Verdict);
        Assert.Equal(VramCapacityVerdict.Adequate, VramCapacityAdvisor.Assess(Gib(8), TargetResolution.P2160).Verdict);
    }

    [Theory]
    [InlineData(2, TargetResolution.P1080)]
    [InlineData(6, TargetResolution.P1440)]
    [InlineData(8, TargetResolution.P2160)]
    [InlineData(16, TargetResolution.P2160)]
    public void Never_promises_fps(double gib, TargetResolution res)
    {
        var a = VramCapacityAdvisor.Assess(Gib(gib), res);
        Assert.False(FpsClaimDetector.ContainsClaim(a.Guidance), a.Guidance);
        Assert.False(string.IsNullOrWhiteSpace(a.Guidance));
    }

    [Fact]
    public void Reports_total_in_gib()
        => Assert.Equal(12.0, VramCapacityAdvisor.Assess(Gib(12), TargetResolution.P1440).TotalVramGib);
}
