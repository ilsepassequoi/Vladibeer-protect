using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class DisplayCableAdvisorTests
{
    [Fact]
    public void No_issue_and_certified_is_fine()
    {
        var a = DisplayCableAdvisor.Advise(signalIssuesObserved: false, cableCertifiedForMode: true);
        Assert.Equal(DisplayCableVerdict.NoIssueCertifiedFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void No_issue_but_unrated_keeps_a_spare_in_mind()
    {
        var a = DisplayCableAdvisor.Advise(signalIssuesObserved: false, cableCertifiedForMode: false);
        Assert.Equal(DisplayCableVerdict.WorksButUnratedKeepSpare, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("fonctionne", a.Advice);
    }

    [Fact]
    public void Issues_with_unrated_cable_should_be_replaced()
    {
        var a = DisplayCableAdvisor.Advise(signalIssuesObserved: true, cableCertifiedForMode: false);
        Assert.Equal(DisplayCableVerdict.ReplaceWithCertified, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("certifié", a.Advice);
    }

    [Fact]
    public void Issues_despite_certified_cable_reseat_or_swap()
    {
        var a = DisplayCableAdvisor.Advise(signalIssuesObserved: true, cableCertifiedForMode: true);
        Assert.Equal(DisplayCableVerdict.CertifiedButIssuesReseatOrSwap, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("Reconnectez", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var issues in new[] { true, false })
            foreach (var certified in new[] { true, false })
            {
                var advice = DisplayCableAdvisor.Advise(issues, certified).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
