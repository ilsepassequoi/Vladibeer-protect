using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MemoryCapacityAdvisorTests
{
    private static long Gib(double g) => (long)(g * 1024d * 1024d * 1024d);

    [Fact]
    public void Zero_bytes_is_unknown()
        => Assert.Equal(MemoryCapacityVerdict.Unknown, MemoryCapacityAdvisor.Assess(0, UsageScenario.General).Verdict);

    [Theory]
    [InlineData(4, MemoryCapacityVerdict.Tight)]
    [InlineData(8, MemoryCapacityVerdict.Adequate)]
    [InlineData(16, MemoryCapacityVerdict.Comfortable)]
    [InlineData(32, MemoryCapacityVerdict.Ample)]
    [InlineData(64, MemoryCapacityVerdict.Ample)]
    public void Gaming_thresholds(double gib, MemoryCapacityVerdict expected)
        => Assert.Equal(expected, MemoryCapacityAdvisor.Assess(Gib(gib), UsageScenario.Competitive).Verdict);

    [Theory]
    [InlineData(8, MemoryCapacityVerdict.Tight)]
    [InlineData(16, MemoryCapacityVerdict.Adequate)]
    [InlineData(32, MemoryCapacityVerdict.Comfortable)]
    [InlineData(64, MemoryCapacityVerdict.Ample)]
    public void Streaming_needs_more(double gib, MemoryCapacityVerdict expected)
        => Assert.Equal(expected, MemoryCapacityAdvisor.Assess(Gib(gib), UsageScenario.Streaming).Verdict);

    [Fact]
    public void Mixed_is_treated_like_streaming()
        => Assert.Equal(MemoryCapacityVerdict.Tight, MemoryCapacityAdvisor.Assess(Gib(8), UsageScenario.Mixed).Verdict);

    [Fact]
    public void Slightly_under_sixteen_rounds_up_for_gaming()
    {
        // 16 Gio - 100 Mio ≈ 15,9 Gio → arrondi à 16 → Confortable (jeu).
        var bytes = Gib(16) - 100L * 1024 * 1024;
        var a = MemoryCapacityAdvisor.Assess(bytes, UsageScenario.General);
        Assert.Equal(MemoryCapacityVerdict.Comfortable, a.Verdict);
    }

    [Fact]
    public void Reports_total_in_gib()
    {
        var a = MemoryCapacityAdvisor.Assess(Gib(32), UsageScenario.General);
        Assert.Equal(32.0, a.TotalGib);
    }

    [Theory]
    [InlineData(4, UsageScenario.General)]
    [InlineData(16, UsageScenario.Competitive)]
    [InlineData(8, UsageScenario.Streaming)]
    [InlineData(64, UsageScenario.Mixed)]
    public void Never_promises_fps(double gib, UsageScenario scenario)
    {
        var a = MemoryCapacityAdvisor.Assess(Gib(gib), scenario);
        Assert.False(FpsClaimDetector.ContainsClaim(a.Guidance), a.Guidance);
        Assert.False(string.IsNullOrWhiteSpace(a.Guidance));
    }

    [Fact]
    public void Unknown_guidance_is_honest()
    {
        var a = MemoryCapacityAdvisor.Assess(-1, UsageScenario.General);
        Assert.Equal(MemoryCapacityVerdict.Unknown, a.Verdict);
        Assert.Contains("indisponible", a.Guidance);
    }
}
