using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class WindowsUpdateInterruptionAdvisorTests
{
    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.General)]
    public void Active_hours_configured_is_protected(UsageScenario sc)
    {
        var a = WindowsUpdateInterruptionAdvisor.Advise(activeHoursConfigured: true, sc);
        Assert.Equal(UpdateInterruptionVerdict.Protected, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Streaming)]
    [InlineData(UsageScenario.Mixed)]
    public void No_active_hours_in_competitive_or_streaming_suggests_configuring(UsageScenario sc)
    {
        var a = WindowsUpdateInterruptionAdvisor.Advise(activeHoursConfigured: false, sc);
        Assert.Equal(UpdateInterruptionVerdict.ConfigureActiveHours, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("heures d'activité", a.Advice);
    }

    [Fact]
    public void No_active_hours_in_general_is_default_acceptable()
    {
        var a = WindowsUpdateInterruptionAdvisor.Advise(activeHoursConfigured: false, UsageScenario.General);
        Assert.Equal(UpdateInterruptionVerdict.DefaultAcceptable, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true, UsageScenario.Competitive)]
    [InlineData(false, UsageScenario.Competitive)]
    [InlineData(false, UsageScenario.General)]
    public void Always_warns_against_disabling_updates(bool active, UsageScenario sc)
    {
        var a = WindowsUpdateInterruptionAdvisor.Advise(active, sc);
        Assert.Contains("NE désactivez PAS", a.Advice);
    }

    [Fact]
    public void Never_promises_fps()
    {
        foreach (var active in new[] { true, false })
            foreach (var sc in new[] { UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.Mixed, UsageScenario.General })
            {
                var a = WindowsUpdateInterruptionAdvisor.Advise(active, sc);
                Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), a.Advice);
                Assert.False(string.IsNullOrWhiteSpace(a.Advice));
            }
    }
}
