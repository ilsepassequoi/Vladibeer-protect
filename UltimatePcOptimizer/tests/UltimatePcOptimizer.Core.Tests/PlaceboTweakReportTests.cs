using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class PlaceboTweakReportTests
{
    // Entrées « propres » (aucun placebo).
    private static NetworkThrottlingIndexAdvice CleanNt() => NetworkThrottlingIndexAdvisor.Advise(10);
    private static Ipv6Advice CleanIp() => Ipv6Advisor.Advise(ipv6Enabled: true);
    private static TcpAutotuningAdvice CleanTcp() =>
        TcpAutotuningAdvisor.Advise(TcpAutotuningLevel.Normal, confirmedBrokenMiddlebox: false);
    private static ReceiveSideScalingAdvice CleanRss() =>
        ReceiveSideScalingAdvisor.Advise(rssSupported: true, rssEnabled: true);
    private static ThreadedOptimizationAdvice CleanTo() =>
        ThreadedOptimizationAdvisor.Advise(ThreadedOptimizationSetting.Auto, troubleshootingSpecificGame: false);

    [Fact]
    public void All_clean_finds_no_placebos()
    {
        var r = PlaceboTweakReport.Evaluate(CleanNt(), CleanIp(), CleanTcp(), CleanRss(), CleanTo());
        Assert.Equal(PlaceboTweakReadiness.NoPlacebosFound, r.Readiness);
        Assert.Equal(0, r.RevertablePlaceboCount);
    }

    [Fact]
    public void One_placebo_is_counted_and_step_reuses_its_advice_verbatim()
    {
        var ipv6Disabled = Ipv6Advisor.Advise(ipv6Enabled: false); // placebo présent
        var r = PlaceboTweakReport.Evaluate(CleanNt(), ipv6Disabled, CleanTcp(), CleanRss(), CleanTo());
        Assert.Equal(PlaceboTweakReadiness.RevertablePlacebosFound, r.Readiness);
        Assert.Equal(1, r.RevertablePlaceboCount);
        Assert.Equal(ipv6Disabled.Advice, r.PrimaryStep);
    }

    [Fact]
    public void Multiple_placebos_counted_and_first_in_order_wins()
    {
        var ntLow = NetworkThrottlingIndexAdvisor.Advise(1);   // placebo présent (1er dans l'ordre)
        var ipv6Disabled = Ipv6Advisor.Advise(ipv6Enabled: false);
        var r = PlaceboTweakReport.Evaluate(ntLow, ipv6Disabled, CleanTcp(), CleanRss(), CleanTo());
        Assert.Equal(PlaceboTweakReadiness.RevertablePlacebosFound, r.Readiness);
        Assert.Equal(2, r.RevertablePlaceboCount);
        Assert.Equal(ntLow.Advice, r.PrimaryStep); // NetworkThrottlingIndex est prioritaire
    }

    [Fact]
    public void All_five_placebos_counted()
    {
        var r = PlaceboTweakReport.Evaluate(
            NetworkThrottlingIndexAdvisor.Advise(1),
            Ipv6Advisor.Advise(ipv6Enabled: false),
            TcpAutotuningAdvisor.Advise(TcpAutotuningLevel.Disabled, confirmedBrokenMiddlebox: false),
            ReceiveSideScalingAdvisor.Advise(rssSupported: true, rssEnabled: false),
            ThreadedOptimizationAdvisor.Advise(ThreadedOptimizationSetting.ForcedOff, troubleshootingSpecificGame: false));
        Assert.Equal(5, r.RevertablePlaceboCount);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<ArgumentNullException>(() =>
            PlaceboTweakReport.Evaluate(null!, CleanIp(), CleanTcp(), CleanRss(), CleanTo()));
        Assert.Throws<ArgumentNullException>(() =>
            PlaceboTweakReport.Evaluate(CleanNt(), null!, CleanTcp(), CleanRss(), CleanTo()));
        Assert.Throws<ArgumentNullException>(() =>
            PlaceboTweakReport.Evaluate(CleanNt(), CleanIp(), null!, CleanRss(), CleanTo()));
        Assert.Throws<ArgumentNullException>(() =>
            PlaceboTweakReport.Evaluate(CleanNt(), CleanIp(), CleanTcp(), null!, CleanTo()));
        Assert.Throws<ArgumentNullException>(() =>
            PlaceboTweakReport.Evaluate(CleanNt(), CleanIp(), CleanTcp(), CleanRss(), null!));
    }

    [Fact]
    public void Never_promises_fps_over_step_and_summary()
    {
        foreach (var ntLow in new[] { true, false })
            foreach (var ipOff in new[] { true, false })
                foreach (var tcpBad in new[] { true, false })
                {
                    var r = PlaceboTweakReport.Evaluate(
                        NetworkThrottlingIndexAdvisor.Advise(ntLow ? 1 : 10),
                        Ipv6Advisor.Advise(ipv6Enabled: !ipOff),
                        TcpAutotuningAdvisor.Advise(
                            tcpBad ? TcpAutotuningLevel.Disabled : TcpAutotuningLevel.Normal, false),
                        CleanRss(),
                        CleanTo());
                    Assert.False(FpsClaimDetector.ContainsClaim(r.PrimaryStep), $"FPS: « {r.PrimaryStep} »");
                    Assert.False(FpsClaimDetector.ContainsClaim(r.Summary), $"FPS: « {r.Summary} »");
                }
    }
}
