using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class AutoHdrAdvisorTests
{
    [Fact]
    public void Hdr_off_means_not_applicable()
    {
        foreach (var conv in new[] { true, false })
            foreach (var wrong in new[] { true, false })
            {
                var a = AutoHdrAdvisor.Advise(displayHdrActive: false, conversionEnabled: conv, looksWrongOnSomeTitles: wrong);
                Assert.Equal(AutoHdrVerdict.NotApplicableHdrOff, a.Verdict);
                Assert.False(a.ChangeSuggested);
            }
    }

    [Fact]
    public void Hdr_on_conversion_off_is_an_optional_try()
    {
        foreach (var wrong in new[] { true, false })
        {
            var a = AutoHdrAdvisor.Advise(displayHdrActive: true, conversionEnabled: false, looksWrongOnSomeTitles: wrong);
            Assert.Equal(AutoHdrVerdict.OptionalTryPerTitle, a.Verdict);
            Assert.False(a.ChangeSuggested);
        }
    }

    [Fact]
    public void Conversion_on_but_wrong_is_flagged_per_title()
    {
        var a = AutoHdrAdvisor.Advise(displayHdrActive: true, conversionEnabled: true, looksWrongOnSomeTitles: true);
        Assert.Equal(AutoHdrVerdict.DisablePerTitleWhereWrong, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Conversion_on_and_fine_is_kept()
    {
        var a = AutoHdrAdvisor.Advise(displayHdrActive: true, conversionEnabled: true, looksWrongOnSomeTitles: false);
        Assert.Equal(AutoHdrVerdict.KeepEnjoyWatchGpuCost, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Flagged_only_when_active_and_wrong_and_never_promises_fps()
    {
        foreach (var hdr in new[] { true, false })
            foreach (var conv in new[] { true, false })
                foreach (var wrong in new[] { true, false })
                {
                    var a = AutoHdrAdvisor.Advise(hdr, conv, wrong);
                    bool expect = hdr && conv && wrong;
                    Assert.Equal(expect, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
