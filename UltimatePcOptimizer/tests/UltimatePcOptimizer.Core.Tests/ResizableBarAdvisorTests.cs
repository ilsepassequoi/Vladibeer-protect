using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ResizableBarAdvisorTests
{
    [Fact]
    public void Unsupported_gpu_takes_precedence()
    {
        var a = ResizableBarAdvisor.Advise(gpuSupports: false, enabled: true, platformReady: true);
        Assert.Equal(ResizableBarVerdict.Unsupported, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Enabled_needs_no_change_but_notes_variable_benefit()
    {
        var a = ResizableBarAdvisor.Advise(true, enabled: true, platformReady: true);
        Assert.Equal(ResizableBarVerdict.Enabled, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("VARIABLE", a.Advice);
    }

    [Fact]
    public void Supported_ready_but_disabled_is_an_optional_enable()
    {
        var a = ResizableBarAdvisor.Advise(true, enabled: false, platformReady: true);
        Assert.Equal(ResizableBarVerdict.DisabledButSupported, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("BIOS", a.Advice);
    }

    [Fact]
    public void Supported_but_platform_not_ready_is_flagged_without_suggesting_enable()
    {
        var a = ResizableBarAdvisor.Advise(true, enabled: false, platformReady: false);
        Assert.Equal(ResizableBarVerdict.PlatformNotReady, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("UEFI", a.Advice);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, true, true)]
    [InlineData(true, false, true)]
    [InlineData(true, false, false)]
    public void Never_promises_fps(bool gpu, bool enabled, bool ready)
    {
        var a = ResizableBarAdvisor.Advise(gpu, enabled, ready);
        Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), a.Advice);
        Assert.False(string.IsNullOrWhiteSpace(a.Advice));
    }
}
