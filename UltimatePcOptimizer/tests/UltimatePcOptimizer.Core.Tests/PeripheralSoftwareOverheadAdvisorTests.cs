using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class PeripheralSoftwareOverheadAdvisorTests
{
    [Fact]
    public void No_suite_means_nothing_to_trim()
    {
        foreach (var relied in new[] { true, false })
            foreach (var tight in new[] { true, false })
            {
                var a = PeripheralSoftwareOverheadAdvisor.Advise(controlSuiteRunning: false, reliedUponForConfig: relied, resourcesTight: tight);
                Assert.Equal(PeripheralSoftwareOverheadVerdict.NoSuiteNothingToTrim, a.Verdict);
                Assert.False(a.ChangeSuggested);
            }
    }

    [Fact]
    public void Relied_upon_suite_is_kept()
    {
        foreach (var tight in new[] { true, false })
        {
            var a = PeripheralSoftwareOverheadAdvisor.Advise(controlSuiteRunning: true, reliedUponForConfig: true, resourcesTight: tight);
            Assert.Equal(PeripheralSoftwareOverheadVerdict.KeepSuiteYouRelyOnIt, a.Verdict);
            Assert.False(a.ChangeSuggested);
        }
    }

    [Fact]
    public void Redundant_suite_with_tight_resources_is_closed()
    {
        var a = PeripheralSoftwareOverheadAdvisor.Advise(controlSuiteRunning: true, reliedUponForConfig: false, resourcesTight: true);
        Assert.Equal(PeripheralSoftwareOverheadVerdict.CloseRedundantSuiteResourcesTight, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Redundant_suite_without_pressure_is_optional()
    {
        var a = PeripheralSoftwareOverheadAdvisor.Advise(controlSuiteRunning: true, reliedUponForConfig: false, resourcesTight: false);
        Assert.Equal(PeripheralSoftwareOverheadVerdict.SuiteOptionalCloseMarginal, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Change_only_when_redundant_and_tight_and_never_promises_fps()
    {
        foreach (var running in new[] { true, false })
            foreach (var relied in new[] { true, false })
                foreach (var tight in new[] { true, false })
                {
                    var a = PeripheralSoftwareOverheadAdvisor.Advise(running, relied, tight);
                    bool expectChange = running && !relied && tight;
                    Assert.Equal(expectChange, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
