using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ConnectionMediumAdvisorTests
{
    [Fact]
    public void Ethernet_is_already_ideal_and_needs_no_change()
    {
        var a = ConnectionMediumAdvisor.Advise(ConnectionMedium.Ethernet, UsageScenario.Competitive);
        Assert.True(a.AlreadyIdeal);
        Assert.False(a.WiredRecommended);
        Assert.Contains("filaire", a.Advice);
    }

    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Mixed)]
    [InlineData(UsageScenario.Streaming)]
    public void WiFi_recommends_wired_for_latency_sensitive_scenarios(UsageScenario scenario)
    {
        var a = ConnectionMediumAdvisor.Advise(ConnectionMedium.WiFi, scenario);
        Assert.True(a.WiredRecommended);
        Assert.False(a.AlreadyIdeal);
        Assert.Contains("Ethernet", a.Advice);
    }

    [Fact]
    public void WiFi_on_general_does_not_push_wired()
    {
        var a = ConnectionMediumAdvisor.Advise(ConnectionMedium.WiFi, UsageScenario.General);
        Assert.False(a.WiredRecommended);
        Assert.Contains("Wi-Fi", a.Advice);
    }

    [Fact]
    public void Unknown_medium_is_not_ideal_and_suggests_checking()
    {
        var a = ConnectionMediumAdvisor.Advise(ConnectionMedium.Unknown, UsageScenario.Competitive);
        Assert.False(a.AlreadyIdeal);
        Assert.False(a.WiredRecommended);
        Assert.Contains("non déterminé", a.Advice);
    }

    [Theory]
    [InlineData(ConnectionMedium.Ethernet)]
    [InlineData(ConnectionMedium.WiFi)]
    [InlineData(ConnectionMedium.Unknown)]
    public void Advice_is_never_empty_and_never_promises_fps(ConnectionMedium medium)
    {
        var a = ConnectionMediumAdvisor.Advise(medium, UsageScenario.Competitive);
        Assert.False(string.IsNullOrWhiteSpace(a.Advice));
        Assert.DoesNotContain("fps", a.Advice, StringComparison.OrdinalIgnoreCase);
    }
}
