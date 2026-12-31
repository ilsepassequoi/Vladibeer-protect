using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class TcpAutotuningAdvisorTests
{
    [Fact]
    public void Normal_is_kept()
    {
        var a = TcpAutotuningAdvisor.Advise(TcpAutotuningLevel.Normal, confirmedBrokenMiddlebox: false);
        Assert.Equal(TcpAutotuningVerdict.NormalDefaultKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(TcpAutotuningLevel.Disabled)]
    [InlineData(TcpAutotuningLevel.Restricted)]
    [InlineData(TcpAutotuningLevel.HighlyRestricted)]
    public void Restricted_without_symptom_reenables(TcpAutotuningLevel level)
    {
        var a = TcpAutotuningAdvisor.Advise(level, confirmedBrokenMiddlebox: false);
        Assert.Equal(TcpAutotuningVerdict.RestrictedReenable, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(TcpAutotuningLevel.Disabled)]
    [InlineData(TcpAutotuningLevel.Restricted)]
    [InlineData(TcpAutotuningLevel.HighlyRestricted)]
    public void Restricted_with_broken_middlebox_is_accepted_workaround(TcpAutotuningLevel level)
    {
        var a = TcpAutotuningAdvisor.Advise(level, confirmedBrokenMiddlebox: true);
        Assert.Equal(TcpAutotuningVerdict.RestrictedWorkaroundForBrokenMiddlebox, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Experimental_returns_to_normal()
    {
        var a = TcpAutotuningAdvisor.Advise(TcpAutotuningLevel.Experimental, confirmedBrokenMiddlebox: false);
        Assert.Equal(TcpAutotuningVerdict.ExperimentalReturnToNormal, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Unknown_gives_no_advice()
    {
        var a = TcpAutotuningAdvisor.Advise(TcpAutotuningLevel.Unknown, confirmedBrokenMiddlebox: false);
        Assert.Equal(TcpAutotuningVerdict.UnknownCannotJudge, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (TcpAutotuningLevel level in System.Enum.GetValues(typeof(TcpAutotuningLevel)))
            foreach (var broken in new[] { true, false })
            {
                var advice = TcpAutotuningAdvisor.Advise(level, broken).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
