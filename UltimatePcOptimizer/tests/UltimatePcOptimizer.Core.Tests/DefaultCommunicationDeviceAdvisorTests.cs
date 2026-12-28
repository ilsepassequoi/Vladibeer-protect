using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class DefaultCommunicationDeviceAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Same_device_is_ideal(bool intentionalSplit)
    {
        var a = DefaultCommunicationDeviceAdvisor.Advise(sameDeviceForBoth: true, intentionalSplit);
        Assert.Equal(DefaultCommunicationDeviceVerdict.SameDeviceIdeal, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Intentional_split_is_fine()
    {
        var a = DefaultCommunicationDeviceAdvisor.Advise(sameDeviceForBoth: false, intentionalSplit: true);
        Assert.Equal(DefaultCommunicationDeviceVerdict.IntentionalSplitFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Unintended_split_aligns()
    {
        var a = DefaultCommunicationDeviceAdvisor.Advise(sameDeviceForBoth: false, intentionalSplit: false);
        Assert.Equal(DefaultCommunicationDeviceVerdict.UnintendedSplitAlign, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var same in new[] { true, false })
            foreach (var intentional in new[] { true, false })
            {
                var advice = DefaultCommunicationDeviceAdvisor.Advise(same, intentional).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
