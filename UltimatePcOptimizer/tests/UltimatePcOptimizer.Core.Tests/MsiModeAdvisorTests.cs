using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MsiModeAdvisorTests
{
    [Fact]
    public void Already_msi_no_symptom_nothing_to_do()
    {
        var a = MsiModeAdvisor.Advise(gpuAlreadyUsingMsi: true, dpcLatencyStutterObserved: false);
        Assert.Equal(MsiModeVerdict.AlreadyMsiNothingToDo, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Already_msi_with_symptom_looks_elsewhere()
    {
        var a = MsiModeAdvisor.Advise(gpuAlreadyUsingMsi: true, dpcLatencyStutterObserved: true);
        Assert.Equal(MsiModeVerdict.AlreadyMsiLookElsewhere, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Line_based_with_symptom_considers_enabling()
    {
        var a = MsiModeAdvisor.Advise(gpuAlreadyUsingMsi: false, dpcLatencyStutterObserved: true);
        Assert.Equal(MsiModeVerdict.ConsiderEnablingMsiCautiously, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Line_based_no_symptom_leaves_it()
    {
        var a = MsiModeAdvisor.Advise(gpuAlreadyUsingMsi: false, dpcLatencyStutterObserved: false);
        Assert.Equal(MsiModeVerdict.LineBasedButNoSymptomLeave, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Only_suggests_change_when_symptom_and_line_based()
    {
        foreach (var msi in new[] { true, false })
            foreach (var symptom in new[] { true, false })
            {
                var a = MsiModeAdvisor.Advise(msi, symptom);
                Assert.Equal(!msi && symptom, a.ChangeSuggested);
                Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
            }
    }
}
