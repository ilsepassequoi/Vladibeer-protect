using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ThreadedOptimizationAdvisorTests
{
    [Fact]
    public void Auto_is_kept()
    {
        var a = ThreadedOptimizationAdvisor.Advise(
            ThreadedOptimizationSetting.Auto, troubleshootingSpecificGame: false);
        Assert.Equal(ThreadedOptimizationVerdict.AutoRecommendedKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Forced_on_without_troubleshooting_returns_to_auto()
    {
        var a = ThreadedOptimizationAdvisor.Advise(
            ThreadedOptimizationSetting.ForcedOn, troubleshootingSpecificGame: false);
        Assert.Equal(ThreadedOptimizationVerdict.ForcedOnReturnToAuto, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Forced_off_without_troubleshooting_returns_to_auto()
    {
        var a = ThreadedOptimizationAdvisor.Advise(
            ThreadedOptimizationSetting.ForcedOff, troubleshootingSpecificGame: false);
        Assert.Equal(ThreadedOptimizationVerdict.ForcedOffReturnToAuto, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(ThreadedOptimizationSetting.ForcedOn)]
    [InlineData(ThreadedOptimizationSetting.ForcedOff)]
    public void Forced_while_troubleshooting_is_accepted_override(ThreadedOptimizationSetting setting)
    {
        var a = ThreadedOptimizationAdvisor.Advise(setting, troubleshootingSpecificGame: true);
        Assert.Equal(ThreadedOptimizationVerdict.ForcedOverrideWhileTroubleshooting, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Unknown_gives_no_advice()
    {
        var a = ThreadedOptimizationAdvisor.Advise(
            ThreadedOptimizationSetting.Unknown, troubleshootingSpecificGame: false);
        Assert.Equal(ThreadedOptimizationVerdict.UnknownCannotJudge, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Only_suggests_change_when_forced_without_troubleshooting()
    {
        foreach (ThreadedOptimizationSetting setting in
                 System.Enum.GetValues(typeof(ThreadedOptimizationSetting)))
            foreach (var troubleshoot in new[] { true, false })
            {
                var a = ThreadedOptimizationAdvisor.Advise(setting, troubleshoot);
                var forced = setting is ThreadedOptimizationSetting.ForcedOn
                    or ThreadedOptimizationSetting.ForcedOff;
                Assert.Equal(forced && !troubleshoot, a.ChangeSuggested);
                Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
            }
    }
}
