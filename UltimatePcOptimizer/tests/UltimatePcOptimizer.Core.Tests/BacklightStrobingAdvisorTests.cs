using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class BacklightStrobingAdvisorTests
{
    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.General)]
    public void Not_supported_takes_precedence(UsageScenario sc)
    {
        var a = BacklightStrobingAdvisor.Advise(monitorSupports: false, adaptiveSyncInUse: false, sc);
        Assert.Equal(StrobingVerdict.NotSupported, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Vrr_in_use_means_skip_even_in_competitive()
    {
        var a = BacklightStrobingAdvisor.Advise(true, adaptiveSyncInUse: true, UsageScenario.Competitive);
        Assert.Equal(StrobingVerdict.SkipConflictsWithVrr, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("VRR", a.Advice);
    }

    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Mixed)]
    public void Competitive_without_vrr_is_worth_trying_with_caveats(UsageScenario sc)
    {
        var a = BacklightStrobingAdvisor.Advise(true, adaptiveSyncInUse: false, sc);
        Assert.Equal(StrobingVerdict.ConsiderForCompetitive, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("ESSAYER", a.Advice);
        Assert.Contains("scintille", a.Advice);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Streaming)]
    public void General_or_streaming_is_optional_preference(UsageScenario sc)
    {
        var a = BacklightStrobingAdvisor.Advise(true, adaptiveSyncInUse: false, sc);
        Assert.Equal(StrobingVerdict.OptionalTradeoff, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps()
    {
        foreach (var supports in new[] { true, false })
            foreach (var vrr in new[] { true, false })
                foreach (var sc in new[] { UsageScenario.Competitive, UsageScenario.Mixed, UsageScenario.Streaming, UsageScenario.General })
                {
                    var a = BacklightStrobingAdvisor.Advise(supports, vrr, sc);
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), a.Advice);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                }
    }
}
