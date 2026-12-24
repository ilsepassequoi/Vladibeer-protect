using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MonitorOverdriveAdvisorTests
{
    [Fact]
    public void No_artifact_means_well_tuned_no_change()
    {
        var a = MonitorOverdriveAdvisor.Advise(MotionArtifact.None);
        Assert.Equal(OverdriveVerdict.WellTuned, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Ghosting_suggests_increasing_overdrive()
    {
        var a = MonitorOverdriveAdvisor.Advise(MotionArtifact.Ghosting);
        Assert.Equal(OverdriveVerdict.IncreaseRecommended, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("Montez", a.Advice);
    }

    [Fact]
    public void Inverse_ghosting_suggests_decreasing_and_warns_max_is_not_best()
    {
        var a = MonitorOverdriveAdvisor.Advise(MotionArtifact.InverseGhosting);
        Assert.Equal(OverdriveVerdict.DecreaseRecommended, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("Baissez", a.Advice);
        Assert.Contains("n'est pas le", a.Advice.ToLowerInvariant());
    }

    [Fact]
    public void Unknown_artifact_is_unknown()
    {
        var a = MonitorOverdriveAdvisor.Advise(MotionArtifact.Unknown);
        Assert.Equal(OverdriveVerdict.Unknown, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(MotionArtifact.None)]
    [InlineData(MotionArtifact.Ghosting)]
    [InlineData(MotionArtifact.InverseGhosting)]
    [InlineData(MotionArtifact.Unknown)]
    public void Never_promises_fps(MotionArtifact artifact)
    {
        var a = MonitorOverdriveAdvisor.Advise(artifact);
        Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), a.Advice);
        Assert.False(string.IsNullOrWhiteSpace(a.Advice));
    }
}
