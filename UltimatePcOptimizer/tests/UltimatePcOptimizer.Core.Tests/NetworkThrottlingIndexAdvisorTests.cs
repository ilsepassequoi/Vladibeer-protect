using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class NetworkThrottlingIndexAdvisorTests
{
    [Fact]
    public void Default_ten_is_healthy()
    {
        var a = NetworkThrottlingIndexAdvisor.Advise(10);
        Assert.Equal(NetworkThrottlingVerdict.DefaultHealthy, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Disabled_is_a_harmless_placebo_not_flagged_for_change()
    {
        var a = NetworkThrottlingIndexAdvisor.Advise(0xFFFFFFFFL);
        Assert.Equal(NetworkThrottlingVerdict.DisabledPlacebo, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("placebo", a.Advice);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(9)]
    public void Below_default_tightens_throttle_and_should_be_restored(long value)
    {
        var a = NetworkThrottlingIndexAdvisor.Advise(value);
        Assert.Equal(NetworkThrottlingVerdict.LoweredBelowDefault, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("resserré", a.Advice);
    }

    [Theory]
    [InlineData(11)]
    [InlineData(70)]
    [InlineData(0xFFFFFFFEL)]
    public void Above_default_but_not_disabled_is_marginal(long value)
    {
        var a = NetworkThrottlingIndexAdvisor.Advise(value);
        Assert.Equal(NetworkThrottlingVerdict.RaisedModestly, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0x100000000L)]
    public void Out_of_dword_range_is_flagged(long value)
    {
        var a = NetworkThrottlingIndexAdvisor.Advise(value);
        Assert.Equal(NetworkThrottlingVerdict.OutOfRange, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_representative_values()
    {
        foreach (var value in new[] { -1L, 0L, 1L, 9L, 10L, 11L, 70L, 0xFFFFFFFEL, 0xFFFFFFFFL, 0x100000000L })
        {
            var advice = NetworkThrottlingIndexAdvisor.Advise(value).Advice;
            Assert.False(string.IsNullOrWhiteSpace(advice));
            Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS ({value}) : « {advice} »");
        }
    }
}
