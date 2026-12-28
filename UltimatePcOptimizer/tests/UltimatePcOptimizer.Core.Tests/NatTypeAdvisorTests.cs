using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class NatTypeAdvisorTests
{
    [Fact]
    public void Open_without_issues_needs_nothing()
    {
        var a = NatTypeAdvisor.Advise(NatType.Open, connectivityIssuesObserved: false);
        Assert.Equal(NatTypeVerdict.OpenNothingToDo, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Open_with_issues_points_elsewhere()
    {
        var a = NatTypeAdvisor.Advise(NatType.Open, connectivityIssuesObserved: true);
        Assert.Equal(NatTypeVerdict.OpenIssuesLookElsewhere, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("pas en cause", a.Advice);
    }

    [Fact]
    public void Moderate_without_issues_is_usually_fine()
    {
        var a = NatTypeAdvisor.Advise(NatType.Moderate, connectivityIssuesObserved: false);
        Assert.Equal(NatTypeVerdict.ModerateUsuallyFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Moderate_with_issues_suggests_opening_up()
    {
        var a = NatTypeAdvisor.Advise(NatType.Moderate, connectivityIssuesObserved: true);
        Assert.Equal(NatTypeVerdict.ModerateOpenUpIfIssues, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("UPnP", a.Advice);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Strict_always_suggests_fix(bool issues)
    {
        var a = NatTypeAdvisor.Advise(NatType.Strict, connectivityIssuesObserved: issues);
        Assert.Equal(NatTypeVerdict.StrictFix, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("double-NAT", a.Advice);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Unknown_asks_to_check_first(bool issues)
    {
        var a = NatTypeAdvisor.Advise(NatType.Unknown, connectivityIssuesObserved: issues);
        Assert.Equal(NatTypeVerdict.UnknownCheck, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var nat in new[] { NatType.Open, NatType.Moderate, NatType.Strict, NatType.Unknown })
            foreach (var issues in new[] { true, false })
            {
                var advice = NatTypeAdvisor.Advise(nat, issues).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
