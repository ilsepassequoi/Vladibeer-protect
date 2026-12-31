using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class PcieAspmAdvisorTests
{
    [Fact]
    public void Off_on_ac_is_optimal_no_change()
    {
        var a = PcieAspmAdvisor.Advise(AspmSetting.Off, onAcPower: true);
        Assert.Equal(PcieAspmVerdict.OffOnAcOptimal, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(AspmSetting.Moderate)]
    [InlineData(AspmSetting.Maximum)]
    public void Savings_on_ac_suggests_turning_off(AspmSetting setting)
    {
        var a = PcieAspmAdvisor.Advise(setting, onAcPower: true);
        Assert.Equal(PcieAspmVerdict.SavingsOnAcConsiderOff, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(AspmSetting.Moderate)]
    [InlineData(AspmSetting.Maximum)]
    public void Savings_on_battery_is_kept_no_change(AspmSetting setting)
    {
        var a = PcieAspmAdvisor.Advise(setting, onAcPower: false);
        Assert.Equal(PcieAspmVerdict.SavingsOnBatteryKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Off_on_battery_is_reconsidered_no_forced_change()
    {
        var a = PcieAspmAdvisor.Advise(AspmSetting.Off, onAcPower: false);
        Assert.Equal(PcieAspmVerdict.OffOnBatteryReconsider, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Ac_savings_advice_stays_honest_about_small_real_difference()
    {
        var a = PcieAspmAdvisor.Advise(AspmSetting.Maximum, onAcPower: true);
        Assert.Contains("très faible", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var setting in new[] { AspmSetting.Off, AspmSetting.Moderate, AspmSetting.Maximum })
            foreach (var ac in new[] { true, false })
            {
                var advice = PcieAspmAdvisor.Advise(setting, ac).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
