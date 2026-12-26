using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class JumboFramesAdvisorTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-9000)]
    public void Non_positive_mtu_is_unknown(int mtu)
    {
        var a = JumboFramesAdvisor.Advise(mtu, bulkLanUseCase: false);
        Assert.Equal(JumboFramesVerdict.Unknown, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(1500)]
    [InlineData(1492)]
    public void Standard_mtu_is_healthy_no_change(int mtu)
    {
        var a = JumboFramesAdvisor.Advise(mtu, bulkLanUseCase: false);
        Assert.Equal(JumboFramesVerdict.StandardHealthy, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Jumbo_with_bulk_lan_need_is_reasonable_no_change()
    {
        var a = JumboFramesAdvisor.Advise(9000, bulkLanUseCase: true);
        Assert.Equal(JumboFramesVerdict.JumboForBulkLanReasonable, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Jumbo_without_lan_need_suggests_returning_to_standard()
    {
        var a = JumboFramesAdvisor.Advise(9000, bulkLanUseCase: false);
        Assert.Equal(JumboFramesVerdict.JumboNoLanUseReconsider, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("1500", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var mtu in new[] { -1, 0, 1492, 1500, 4000, 9000 })
            foreach (var bulk in new[] { true, false })
            {
                var advice = JumboFramesAdvisor.Advise(mtu, bulk).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
