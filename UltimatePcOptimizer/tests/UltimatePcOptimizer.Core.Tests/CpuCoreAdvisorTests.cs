using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class CpuCoreAdvisorTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Non_positive_cores_is_unknown(int cores)
        => Assert.Equal(CpuCoreAdequacy.Unknown, CpuCoreAdvisor.Assess(cores, cores, UsageScenario.General).Adequacy);

    [Theory]
    [InlineData(2, CpuCoreAdequacy.Tight)]
    [InlineData(4, CpuCoreAdequacy.Adequate)]
    [InlineData(6, CpuCoreAdequacy.Comfortable)]
    [InlineData(8, CpuCoreAdequacy.Ample)]
    [InlineData(16, CpuCoreAdequacy.Ample)]
    public void Gaming_thresholds(int cores, CpuCoreAdequacy expected)
        => Assert.Equal(expected, CpuCoreAdvisor.Assess(cores, cores * 2, UsageScenario.Competitive).Adequacy);

    [Theory]
    [InlineData(4, CpuCoreAdequacy.Tight)]
    [InlineData(6, CpuCoreAdequacy.Adequate)]
    [InlineData(8, CpuCoreAdequacy.Comfortable)]
    [InlineData(12, CpuCoreAdequacy.Ample)]
    public void Streaming_needs_more(int cores, CpuCoreAdequacy expected)
        => Assert.Equal(expected, CpuCoreAdvisor.Assess(cores, cores * 2, UsageScenario.Streaming).Adequacy);

    [Fact]
    public void Mixed_is_treated_like_streaming()
        => Assert.Equal(CpuCoreAdequacy.Tight, CpuCoreAdvisor.Assess(4, 8, UsageScenario.Mixed).Adequacy);

    [Fact]
    public void Smt_is_noted_when_logical_exceeds_physical()
    {
        var a = CpuCoreAdvisor.Assess(6, 12, UsageScenario.General);
        Assert.Contains("SMT", a.Guidance);
        Assert.Contains("12 threads", a.Guidance);
    }

    [Fact]
    public void No_smt_note_when_logical_equals_physical()
    {
        var a = CpuCoreAdvisor.Assess(6, 6, UsageScenario.General);
        Assert.DoesNotContain("SMT", a.Guidance);
    }

    [Theory]
    [InlineData(2, UsageScenario.General)]
    [InlineData(6, UsageScenario.Competitive)]
    [InlineData(4, UsageScenario.Streaming)]
    [InlineData(16, UsageScenario.Mixed)]
    public void Never_promises_fps(int cores, UsageScenario scenario)
    {
        var a = CpuCoreAdvisor.Assess(cores, cores * 2, scenario);
        Assert.False(FpsClaimDetector.ContainsClaim(a.Guidance), a.Guidance);
        Assert.False(string.IsNullOrWhiteSpace(a.Guidance));
    }

    [Fact]
    public void Reports_core_counts()
    {
        var a = CpuCoreAdvisor.Assess(8, 16, UsageScenario.General);
        Assert.Equal(8, a.PhysicalCores);
        Assert.Equal(16, a.LogicalCores);
    }
}
