using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ServiceTweaksReportTests
{
    // Raccourcis produisant des sous-avis réels.
    private static SysMainAdvice SysLeave() => SysMainAdvisor.Advise(true, true, false);            // RunningLeaveIt (false)
    private static SysMainAdvice SysHddThrash() => SysMainAdvisor.Advise(true, false, true);        // HddReasonable (true)
    private static SearchIndexingAdvice SearchLeave() => SearchIndexingAdvisor.Advise(true, true, false);   // RunningLeaveIt (false)
    private static SearchIndexingAdvice SearchHddThrash() => SearchIndexingAdvisor.Advise(true, false, true); // HddReasonable (true)
    private static TelemetryServiceAdvice TelemLeave() => TelemetryServiceAdvisor.Advise(true, false);  // NoPerfReason (false)
    private static TelemetryServiceAdvice TelemPrivacy() => TelemetryServiceAdvisor.Advise(true, true); // DisableForPrivacy (true)

    [Fact]
    public void Nothing_warranted_tells_the_user_to_leave_services_alone()
    {
        var r = ServiceTweaksReport.Evaluate(SysLeave(), SearchLeave(), TelemLeave());
        Assert.Equal(ServiceTweaksReadiness.LeaveThemAlone, r.Readiness);
        Assert.Equal(0, r.ChangesWarranted);
        Assert.Contains("placebo", r.PrimaryStep);
    }

    [Fact]
    public void A_single_telemetry_privacy_action_is_surfaced()
    {
        var telem = TelemPrivacy();
        var r = ServiceTweaksReport.Evaluate(SysLeave(), SearchLeave(), telem);
        Assert.Equal(ServiceTweaksReadiness.SomeActionWarranted, r.Readiness);
        Assert.Equal(1, r.ChangesWarranted);
        Assert.Equal(telem.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Storage_reliability_takes_priority_over_privacy_for_the_primary_step()
    {
        var sys = SysHddThrash();
        var r = ServiceTweaksReport.Evaluate(sys, SearchLeave(), TelemPrivacy());
        Assert.Equal(ServiceTweaksReadiness.SomeActionWarranted, r.Readiness);
        Assert.Equal(2, r.ChangesWarranted);
        Assert.Equal(sys.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Search_comes_before_telemetry_when_sysmain_is_fine()
    {
        var search = SearchHddThrash();
        var r = ServiceTweaksReport.Evaluate(SysLeave(), search, TelemPrivacy());
        Assert.Equal(2, r.ChangesWarranted);
        Assert.Equal(search.Advice, r.PrimaryStep);
    }

    [Fact]
    public void All_three_warranted_counts_three_and_leads_with_sysmain()
    {
        var sys = SysHddThrash();
        var r = ServiceTweaksReport.Evaluate(sys, SearchHddThrash(), TelemPrivacy());
        Assert.Equal(3, r.ChangesWarranted);
        Assert.Equal(sys.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<ArgumentNullException>(() => ServiceTweaksReport.Evaluate(null!, SearchLeave(), TelemLeave()));
        Assert.Throws<ArgumentNullException>(() => ServiceTweaksReport.Evaluate(SysLeave(), null!, TelemLeave()));
        Assert.Throws<ArgumentNullException>(() => ServiceTweaksReport.Evaluate(SysLeave(), SearchLeave(), null!));
    }

    [Fact]
    public void Summary_lists_all_three_sub_verdicts()
    {
        var r = ServiceTweaksReport.Evaluate(SysLeave(), SearchLeave(), TelemLeave());
        Assert.Contains("SysMain", r.Summary);
        Assert.Contains("indexation", r.Summary);
        Assert.Contains("télémétrie", r.Summary);
    }

    [Fact]
    public void Never_promises_fps_across_combinations()
    {
        SysMainAdvice[] sys = { SysLeave(), SysHddThrash() };
        SearchIndexingAdvice[] search = { SearchLeave(), SearchHddThrash() };
        TelemetryServiceAdvice[] telem = { TelemLeave(), TelemPrivacy() };
        foreach (var s in sys)
            foreach (var se in search)
                foreach (var t in telem)
                {
                    var r = ServiceTweaksReport.Evaluate(s, se, t);
                    Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep), $"Étape : « {r.PrimaryStep} »");
                    Assert.False(FpsClaimDetector.ContainsClaim(r.Summary), $"Résumé : « {r.Summary} »");
                }
    }
}
