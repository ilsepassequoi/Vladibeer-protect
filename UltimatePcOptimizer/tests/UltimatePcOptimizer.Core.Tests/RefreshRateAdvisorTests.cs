using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class RefreshRateAdvisorTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-60)]
    public void Non_positive_hz_is_unknown(int hz)
        => Assert.Equal(RefreshAdequacy.Unknown, RefreshRateAdvisor.Assess(hz, UsageScenario.Competitive).Adequacy);

    [Theory]
    [InlineData(60, RefreshAdequacy.Low)]
    [InlineData(120, RefreshAdequacy.Adequate)]
    [InlineData(144, RefreshAdequacy.Good)]
    [InlineData(165, RefreshAdequacy.Good)]
    [InlineData(240, RefreshAdequacy.Ample)]
    [InlineData(360, RefreshAdequacy.Ample)]
    public void Competitive_thresholds(int hz, RefreshAdequacy expected)
        => Assert.Equal(expected, RefreshRateAdvisor.Assess(hz, UsageScenario.Competitive).Adequacy);

    [Theory]
    [InlineData(30, RefreshAdequacy.Low)]
    [InlineData(60, RefreshAdequacy.Adequate)]
    [InlineData(75, RefreshAdequacy.Adequate)]
    [InlineData(90, RefreshAdequacy.Good)]
    [InlineData(144, RefreshAdequacy.Ample)]
    public void General_use_is_less_demanding(int hz, RefreshAdequacy expected)
        => Assert.Equal(expected, RefreshRateAdvisor.Assess(hz, UsageScenario.General).Adequacy);

    [Fact]
    public void Mixed_is_grouped_with_competitive()
        => Assert.Equal(RefreshAdequacy.Low, RefreshRateAdvisor.Assess(60, UsageScenario.Mixed).Adequacy);

    [Fact]
    public void Streaming_is_grouped_with_general()
        => Assert.Equal(RefreshAdequacy.Adequate, RefreshRateAdvisor.Assess(60, UsageScenario.Streaming).Adequacy);

    [Fact]
    public void Sixty_hz_is_low_for_competitive_but_adequate_for_general()
    {
        Assert.Equal(RefreshAdequacy.Low, RefreshRateAdvisor.Assess(60, UsageScenario.Competitive).Adequacy);
        Assert.Equal(RefreshAdequacy.Adequate, RefreshRateAdvisor.Assess(60, UsageScenario.General).Adequacy);
    }

    [Theory]
    [InlineData(60, UsageScenario.Competitive)]
    [InlineData(144, UsageScenario.Mixed)]
    [InlineData(30, UsageScenario.General)]
    [InlineData(240, UsageScenario.Streaming)]
    public void Never_promises_fps(int hz, UsageScenario scenario)
    {
        var a = RefreshRateAdvisor.Assess(hz, scenario);
        Assert.False(FpsClaimDetector.ContainsClaim(a.Guidance), a.Guidance);
        Assert.False(string.IsNullOrWhiteSpace(a.Guidance));
    }

    [Fact]
    public void Reports_the_hz()
        => Assert.Equal(165, RefreshRateAdvisor.Assess(165, UsageScenario.Competitive).RefreshHz);
}
