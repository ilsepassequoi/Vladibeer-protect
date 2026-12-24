using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class PowerPlanAdvisorTests
{
    [Fact]
    public void Unknown_plan_is_unknown()
        => Assert.Equal(PowerPlanVerdict.Unknown,
            PowerPlanAdvisor.Assess(PowerPlanKind.Unknown, UsageScenario.Competitive, onBattery: false).Verdict);

    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Streaming)]
    [InlineData(UsageScenario.Mixed)]
    public void Balanced_is_ideal_everywhere(UsageScenario scenario)
        => Assert.Equal(PowerPlanVerdict.Ideal,
            PowerPlanAdvisor.Assess(PowerPlanKind.Balanced, scenario, onBattery: false).Verdict);

    [Fact]
    public void High_performance_on_ac_is_ideal_for_competitive()
        => Assert.Equal(PowerPlanVerdict.Ideal,
            PowerPlanAdvisor.Assess(PowerPlanKind.HighPerformance, UsageScenario.Competitive, onBattery: false).Verdict);

    [Fact]
    public void High_performance_on_ac_is_only_acceptable_for_general_use()
        => Assert.Equal(PowerPlanVerdict.Acceptable,
            PowerPlanAdvisor.Assess(PowerPlanKind.HighPerformance, UsageScenario.General, onBattery: false).Verdict);

    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.General)]
    public void High_performance_on_battery_is_too_greedy(UsageScenario scenario)
        => Assert.Equal(PowerPlanVerdict.SuboptimalHigh,
            PowerPlanAdvisor.Assess(PowerPlanKind.HighPerformance, scenario, onBattery: true).Verdict);

    [Fact]
    public void Ultimate_on_ac_is_only_acceptable_marginal_gain()
        => Assert.Equal(PowerPlanVerdict.Acceptable,
            PowerPlanAdvisor.Assess(PowerPlanKind.Ultimate, UsageScenario.Competitive, onBattery: false).Verdict);

    [Fact]
    public void Ultimate_on_battery_is_too_greedy()
        => Assert.Equal(PowerPlanVerdict.SuboptimalHigh,
            PowerPlanAdvisor.Assess(PowerPlanKind.Ultimate, UsageScenario.Competitive, onBattery: true).Verdict);

    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.General)]
    public void Power_saver_on_ac_is_too_throttled(UsageScenario scenario)
        => Assert.Equal(PowerPlanVerdict.SuboptimalLow,
            PowerPlanAdvisor.Assess(PowerPlanKind.PowerSaver, scenario, onBattery: false).Verdict);

    [Fact]
    public void Power_saver_on_battery_is_an_accepted_tradeoff()
    {
        var a = PowerPlanAdvisor.Assess(PowerPlanKind.PowerSaver, UsageScenario.General, onBattery: true);
        Assert.Equal(PowerPlanVerdict.Acceptable, a.Verdict);
        Assert.Contains("autonomie", a.Guidance);
    }

    [Theory]
    [InlineData(PowerPlanKind.PowerSaver, UsageScenario.Competitive, false)]
    [InlineData(PowerPlanKind.Balanced, UsageScenario.Mixed, false)]
    [InlineData(PowerPlanKind.HighPerformance, UsageScenario.Competitive, false)]
    [InlineData(PowerPlanKind.HighPerformance, UsageScenario.General, true)]
    [InlineData(PowerPlanKind.Ultimate, UsageScenario.Streaming, false)]
    public void Never_promises_fps(PowerPlanKind plan, UsageScenario scenario, bool onBattery)
    {
        var a = PowerPlanAdvisor.Assess(plan, scenario, onBattery);
        Assert.False(FpsClaimDetector.ContainsClaim(a.Guidance), a.Guidance);
        Assert.False(string.IsNullOrWhiteSpace(a.Guidance));
    }

    [Fact]
    public void Reports_the_plan()
        => Assert.Equal(PowerPlanKind.Balanced,
            PowerPlanAdvisor.Assess(PowerPlanKind.Balanced, UsageScenario.General, onBattery: false).Plan);
}
