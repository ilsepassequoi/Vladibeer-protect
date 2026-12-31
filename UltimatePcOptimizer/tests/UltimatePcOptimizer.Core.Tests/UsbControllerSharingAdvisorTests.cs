using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class UsbControllerSharingAdvisorTests
{
    [Fact]
    public void No_sharing_no_symptom_is_nothing_to_do()
    {
        var a = UsbControllerSharingAdvisor.Advise(multipleDemandingDevicesOnOneController: false, symptomObserved: false);
        Assert.Equal(UsbControllerSharingVerdict.NoContentionNothingToDo, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Symptom_without_sharing_points_elsewhere()
    {
        var a = UsbControllerSharingAdvisor.Advise(multipleDemandingDevicesOnOneController: false, symptomObserved: true);
        Assert.Equal(UsbControllerSharingVerdict.SymptomButNoSharingLookElsewhere, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Sharing_without_symptom_is_informational()
    {
        var a = UsbControllerSharingAdvisor.Advise(multipleDemandingDevicesOnOneController: true, symptomObserved: false);
        Assert.Equal(UsbControllerSharingVerdict.SharingNoSymptomAware, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Sharing_with_symptom_suggests_redistributing()
    {
        var a = UsbControllerSharingAdvisor.Advise(multipleDemandingDevicesOnOneController: true, symptomObserved: true);
        Assert.Equal(UsbControllerSharingVerdict.SharingWithSymptomRedistribute, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("port arrière direct", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var sharing in new[] { true, false })
            foreach (var symptom in new[] { true, false })
            {
                var advice = UsbControllerSharingAdvisor.Advise(sharing, symptom).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
