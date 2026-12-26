using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class Ipv6AdvisorTests
{
    [Fact]
    public void Enabled_is_default_healthy_no_change()
    {
        var a = Ipv6Advisor.Advise(ipv6Enabled: true);
        Assert.Equal(Ipv6Verdict.EnabledDefaultHealthy, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("routage", a.Advice);
    }

    [Fact]
    public void Disabled_is_a_placebo_to_reenable()
    {
        var a = Ipv6Advisor.Advise(ipv6Enabled: false);
        Assert.Equal(Ipv6Verdict.DisabledPlaceboReenable, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("placebo", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_in_either_state()
    {
        foreach (var enabled in new[] { true, false })
        {
            var advice = Ipv6Advisor.Advise(enabled).Advice;
            Assert.False(string.IsNullOrWhiteSpace(advice));
            Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
        }
    }
}
