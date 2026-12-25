using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class SysMainAdvisorTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void Disabled_needs_no_action(bool ssd, bool thrashing)
    {
        var a = SysMainAdvisor.Advise(sysMainRunning: false, systemDriveIsSsd: ssd,
            sustainedDiskThrashingAttributed: thrashing);
        Assert.Equal(SysMainVerdict.Disabled, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Running_without_problem_is_left_alone_as_a_placebo_to_avoid(bool ssd)
    {
        var a = SysMainAdvisor.Advise(sysMainRunning: true, systemDriveIsSsd: ssd,
            sustainedDiskThrashingAttributed: false);
        Assert.Equal(SysMainVerdict.RunningLeaveIt, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("placebo", a.Advice);
    }

    [Fact]
    public void Running_with_thrashing_on_ssd_says_verify_first()
    {
        var a = SysMainAdvisor.Advise(sysMainRunning: true, systemDriveIsSsd: true,
            sustainedDiskThrashingAttributed: true);
        Assert.Equal(SysMainVerdict.RunningThrashingVerifyFirst, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("RARE sur SSD", a.Advice);
    }

    [Fact]
    public void Running_with_thrashing_on_hdd_makes_disabling_reasonable()
    {
        var a = SysMainAdvisor.Advise(sysMainRunning: true, systemDriveIsSsd: false,
            sustainedDiskThrashingAttributed: true);
        Assert.Equal(SysMainVerdict.RunningThrashingHddReasonable, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("disque mécanique", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_states()
    {
        foreach (var running in new[] { true, false })
            foreach (var ssd in new[] { true, false })
                foreach (var thrashing in new[] { true, false })
                {
                    var advice = SysMainAdvisor.Advise(running, ssd, thrashing).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
