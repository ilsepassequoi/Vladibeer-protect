using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class DirectStorageAdvisorTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void Game_without_directstorage_has_nothing_to_enable(bool nvme, bool drivers)
    {
        var a = DirectStorageAdvisor.Advise(nvmeSsd: nvme, gameSupportsDirectStorage: false, gpuDriversCurrent: drivers);
        Assert.Equal(DirectStorageVerdict.GameDoesNotUseIt, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Supported_but_not_nvme_points_to_storage(bool drivers)
    {
        var a = DirectStorageAdvisor.Advise(nvmeSsd: false, gameSupportsDirectStorage: true, gpuDriversCurrent: drivers);
        Assert.Equal(DirectStorageVerdict.SupportedButNotNvme, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("NVMe", a.Advice);
    }

    [Fact]
    public void Supported_nvme_old_drivers_suggests_update()
    {
        var a = DirectStorageAdvisor.Advise(nvmeSsd: true, gameSupportsDirectStorage: true, gpuDriversCurrent: false);
        Assert.Equal(DirectStorageVerdict.SupportedUpdateDrivers, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Supported_nvme_current_drivers_is_ready()
    {
        var a = DirectStorageAdvisor.Advise(nvmeSsd: true, gameSupportsDirectStorage: true, gpuDriversCurrent: true);
        Assert.Equal(DirectStorageVerdict.ReadyFastLoading, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var nvme in new[] { true, false })
            foreach (var supported in new[] { true, false })
                foreach (var drivers in new[] { true, false })
                {
                    var advice = DirectStorageAdvisor.Advise(nvme, supported, drivers).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
