using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class DeliveryOptimizationAdvisorTests
{
    private static readonly UsageScenario[] Scenarios =
    {
        UsageScenario.General, UsageScenario.Competitive, UsageScenario.Streaming, UsageScenario.Mixed
    };

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Streaming)]
    public void Unknown_mode_gives_no_advice(UsageScenario scenario)
    {
        var a = DeliveryOptimizationAdvisor.Advise(DeliveryOptimizationPeering.Unknown, scenario);
        Assert.Equal(DeliveryOptimizationVerdict.Unknown, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Streaming)]
    [InlineData(UsageScenario.Mixed)]
    public void Off_has_no_internet_upload(UsageScenario scenario)
    {
        var a = DeliveryOptimizationAdvisor.Advise(DeliveryOptimizationPeering.Off, scenario);
        Assert.Equal(DeliveryOptimizationVerdict.NoInternetUpload, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("désactivé", a.Advice);
    }

    [Theory]
    [InlineData(UsageScenario.Competitive)]
    [InlineData(UsageScenario.Streaming)]
    public void Lan_only_is_internal_and_fine(UsageScenario scenario)
    {
        var a = DeliveryOptimizationAdvisor.Advise(DeliveryOptimizationPeering.LanOnly, scenario);
        Assert.Equal(DeliveryOptimizationVerdict.NoInternetUpload, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("réseau local", a.Advice);
    }

    [Theory]
    [InlineData(UsageScenario.Streaming)]
    [InlineData(UsageScenario.Mixed)]
    public void Internet_peering_while_streaming_should_be_disabled(UsageScenario scenario)
    {
        var a = DeliveryOptimizationAdvisor.Advise(DeliveryOptimizationPeering.Internet, scenario);
        Assert.Equal(DeliveryOptimizationVerdict.DisableInternetPeeringForStreaming, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("montant", a.Advice);
    }

    [Theory]
    [InlineData(UsageScenario.General)]
    [InlineData(UsageScenario.Competitive)]
    public void Internet_peering_outside_streaming_is_minor_and_optional(UsageScenario scenario)
    {
        var a = DeliveryOptimizationAdvisor.Advise(DeliveryOptimizationPeering.Internet, scenario);
        Assert.Equal(DeliveryOptimizationVerdict.InternetPeeringMinorForNonStreaming, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("mineur", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_states()
    {
        foreach (var peering in new[]
                 {
                     DeliveryOptimizationPeering.Unknown, DeliveryOptimizationPeering.Off,
                     DeliveryOptimizationPeering.LanOnly, DeliveryOptimizationPeering.Internet
                 })
            foreach (var s in Scenarios)
            {
                var advice = DeliveryOptimizationAdvisor.Advise(peering, s).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
