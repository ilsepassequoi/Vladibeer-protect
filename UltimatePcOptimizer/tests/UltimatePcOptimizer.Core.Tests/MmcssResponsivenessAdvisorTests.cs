using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MmcssResponsivenessAdvisorTests
{
    [Fact]
    public void Default_twenty_is_healthy()
    {
        var a = MmcssResponsivenessAdvisor.Advise(20);
        Assert.Equal(MmcssResponsivenessVerdict.DefaultHealthy, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("ne la mettez pas à", a.Advice);
    }

    [Fact]
    public void Zero_is_risky_and_should_be_restored()
    {
        var a = MmcssResponsivenessAdvisor.Advise(0);
        Assert.Equal(MmcssResponsivenessVerdict.SetToZeroRisky, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("audio", a.Advice);
        Assert.Contains("placebo", a.Advice);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(19)]
    public void Lowered_but_nonzero_is_marginal_and_left_to_the_user(int value)
    {
        var a = MmcssResponsivenessAdvisor.Advise(value);
        Assert.Equal(MmcssResponsivenessVerdict.LoweredModestly, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    [InlineData(255)]
    public void Out_of_range_is_flagged_as_unusual(int value)
    {
        var a = MmcssResponsivenessAdvisor.Advise(value);
        Assert.Equal(MmcssResponsivenessVerdict.UnusualValue, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void High_but_in_range_value_is_treated_as_lowered_branch_only_below_default()
    {
        // 50 (> défaut, mais ≤ 100) tombe dans la branche « abaissée/autre » : marginal, non nul.
        var a = MmcssResponsivenessAdvisor.Advise(50);
        Assert.Equal(MmcssResponsivenessVerdict.LoweredModestly, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_a_wide_value_range()
    {
        foreach (var value in new[] { -5, -1, 0, 1, 5, 10, 19, 20, 21, 50, 100, 101, 255 })
        {
            var advice = MmcssResponsivenessAdvisor.Advise(value).Advice;
            Assert.False(string.IsNullOrWhiteSpace(advice));
            Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS ({value}) : « {advice} »");
        }
    }
}
