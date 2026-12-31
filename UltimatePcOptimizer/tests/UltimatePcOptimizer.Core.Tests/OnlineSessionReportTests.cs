using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class OnlineSessionReportTests
{
    [Fact]
    public void Null_subadvices_throw()
    {
        var nat = NatTypeAdvisor.Advise(NatType.Open, false);
        var region = ServerRegionAdvisor.Advise(false, true);
        Assert.Throws<ArgumentNullException>(() => OnlineSessionReport.Evaluate(null!, region));
        Assert.Throws<ArgumentNullException>(() => OnlineSessionReport.Evaluate(nat, null!));
    }

    [Fact]
    public void Both_fine_is_ready()
    {
        var nat = NatTypeAdvisor.Advise(NatType.Open, connectivityIssuesObserved: false);
        var region = ServerRegionAdvisor.Advise(highPingOrRubberbandingObserved: false, onNearestRegion: true);
        var r = OnlineSessionReport.Evaluate(nat, region);
        Assert.Equal(OnlineSessionReadiness.Ready, r.Readiness);
        Assert.Contains("prete", r.Summary);
    }

    [Fact]
    public void Strict_nat_dominates_and_reuses_its_text()
    {
        var nat = NatTypeAdvisor.Advise(NatType.Strict, connectivityIssuesObserved: false);
        var region = ServerRegionAdvisor.Advise(highPingOrRubberbandingObserved: true, onNearestRegion: false);
        var r = OnlineSessionReport.Evaluate(nat, region);
        Assert.Equal(OnlineSessionReadiness.ActionWouldImprove, r.Readiness);
        Assert.Equal(nat.Advice, r.PrimaryStep);
        Assert.Contains("joignabilite", r.Summary);
    }

    [Fact]
    public void Region_dominates_when_nat_is_fine()
    {
        var nat = NatTypeAdvisor.Advise(NatType.Open, connectivityIssuesObserved: false);
        var region = ServerRegionAdvisor.Advise(highPingOrRubberbandingObserved: true, onNearestRegion: false);
        var r = OnlineSessionReport.Evaluate(nat, region);
        Assert.Equal(OnlineSessionReadiness.ActionWouldImprove, r.Readiness);
        Assert.Equal(region.Advice, r.PrimaryStep);
        Assert.Contains("region", r.Summary);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var natType in new[] { NatType.Open, NatType.Moderate, NatType.Strict, NatType.Unknown })
            foreach (var natIssues in new[] { true, false })
                foreach (var highPing in new[] { true, false })
                    foreach (var nearest in new[] { true, false })
                    {
                        var nat = NatTypeAdvisor.Advise(natType, natIssues);
                        var region = ServerRegionAdvisor.Advise(highPing, nearest);
                        var r = OnlineSessionReport.Evaluate(nat, region);
                        Assert.False(string.IsNullOrWhiteSpace(r.PrimaryStep));
                        Assert.False(string.IsNullOrWhiteSpace(r.Summary));
                        Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep), $"FPS (étape) : « {r.PrimaryStep} »");
                        Assert.False(FpsClaimDetector.ContainsClaim(r.Summary), $"FPS (résumé) : « {r.Summary} »");
                    }
    }
}
