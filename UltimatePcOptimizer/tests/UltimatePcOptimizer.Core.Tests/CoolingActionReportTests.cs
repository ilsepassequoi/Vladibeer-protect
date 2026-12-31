using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class CoolingActionReportTests
{
    private static CaseAirflowAdvice Airflow(bool throttle, bool dust, bool obstructed)
        => CaseAirflowAdvisor.Advise(throttle, dust, obstructed);

    private static FanCurveAdvice Fan(bool throttle, bool loud)
        => FanCurveAdvisor.Advise(throttle, loud);

    private static ThermalPasteAdvice Paste(bool throttle, bool old, bool ruledOut)
        => ThermalPasteAdvisor.Advise(throttle, old, ruledOut);

    [Fact]
    public void All_adequate_is_adequate_and_anchors_on_airflow()
    {
        var airflow = Airflow(false, false, false);            // NoThrottlingKeepClean, no change
        var fan = Fan(false, false);                           // BalancedNoChange, no change
        var paste = Paste(false, false, false);                // NoThrottlingNotNeeded, no change
        var r = CoolingActionReport.Evaluate(airflow, fan, paste);
        Assert.Equal(CoolingActionReadiness.Adequate, r.Readiness);
        Assert.Equal(airflow.Advice, r.PrimaryStep);
        Assert.Contains("Refroidissement adequat", r.Summary);
    }

    [Fact]
    public void Airflow_action_takes_priority()
    {
        var airflow = Airflow(true, true, false);              // CleanDustFirst, change
        var fan = Fan(true, false);                            // ThrottlingRaiseCurve, change
        var paste = Paste(true, true, true);                   // RepasteLikelyToHelp, change
        var r = CoolingActionReport.Evaluate(airflow, fan, paste);
        Assert.Equal(CoolingActionReadiness.ActionWouldImprove, r.Readiness);
        Assert.Equal(airflow.Advice, r.PrimaryStep);
        Assert.Contains("boitier/poussiere", r.Summary);
    }

    [Fact]
    public void Fan_action_is_next_when_airflow_clear()
    {
        var airflow = Airflow(true, false, false);             // CaseLevelClearLookDeeper, no change
        var fan = Fan(true, false);                            // ThrottlingRaiseCurve, change
        var paste = Paste(true, true, true);                   // RepasteLikelyToHelp, change
        var r = CoolingActionReport.Evaluate(airflow, fan, paste);
        Assert.Equal(fan.Advice, r.PrimaryStep);
        Assert.Contains("courbe de ventilation", r.Summary);
    }

    [Fact]
    public void Paste_action_is_last_resort()
    {
        var airflow = Airflow(true, false, false);             // no change
        var fan = Fan(false, false);                           // BalancedNoChange, no change
        var paste = Paste(true, true, true);                   // RepasteLikelyToHelp, change
        var r = CoolingActionReport.Evaluate(airflow, fan, paste);
        Assert.Equal(paste.Advice, r.PrimaryStep);
        Assert.Contains("pate thermique (invasif", r.Summary);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        var airflow = Airflow(false, false, false);
        var fan = Fan(false, false);
        var paste = Paste(false, false, false);
        Assert.Throws<ArgumentNullException>(() => CoolingActionReport.Evaluate(null!, fan, paste));
        Assert.Throws<ArgumentNullException>(() => CoolingActionReport.Evaluate(airflow, null!, paste));
        Assert.Throws<ArgumentNullException>(() => CoolingActionReport.Evaluate(airflow, fan, null!));
    }

    [Fact]
    public void Never_promises_fps_across_representative_combinations()
    {
        var airflowCases = new[]
        {
            Airflow(false, false, false), Airflow(true, true, false),
            Airflow(true, false, true), Airflow(true, false, false)
        };
        var fanCases = new[] { Fan(false, false), Fan(true, false), Fan(true, true), Fan(false, true) };
        var pasteCases = new[]
        {
            Paste(false, false, false), Paste(true, false, false),
            Paste(true, true, false), Paste(true, true, true)
        };

        foreach (var airflow in airflowCases)
            foreach (var fan in fanCases)
                foreach (var paste in pasteCases)
                {
                    var r = CoolingActionReport.Evaluate(airflow, fan, paste);
                    Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep), $"PrimaryStep : {r.PrimaryStep}");
                    Assert.False(FpsClaimDetector.ContainsClaim(r.Summary), $"Summary : {r.Summary}");
                }
    }
}
