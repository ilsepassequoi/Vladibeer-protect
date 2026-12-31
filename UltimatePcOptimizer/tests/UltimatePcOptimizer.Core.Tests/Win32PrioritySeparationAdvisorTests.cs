using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class Win32PrioritySeparationAdvisorTests
{
    [Fact]
    public void Programs_default_is_healthy_no_change()
    {
        var a = Win32PrioritySeparationAdvisor.Advise(Win32PrioritySeparationAdvisor.ProgramsValue);
        Assert.Equal(Win32PrioritySeparationVerdict.ProgramsDefaultHealthy, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Background_services_is_suggested_back_to_programs()
    {
        var a = Win32PrioritySeparationAdvisor.Advise(Win32PrioritySeparationAdvisor.BackgroundServicesValue);
        Assert.Equal(Win32PrioritySeparationVerdict.BackgroundServices, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("premier plan", a.Advice);
    }

    [Theory]
    [InlineData(21)]  // 0x15
    [InlineData(41)]  // 0x29
    [InlineData(42)]  // 0x2A
    [InlineData(0)]
    public void Exotic_in_range_values_are_placebo(int value)
    {
        var a = Win32PrioritySeparationAdvisor.Advise(value);
        Assert.Equal(Win32PrioritySeparationVerdict.ExoticValuePlacebo, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("aucun gain fiable", a.Advice);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(64)]
    [InlineData(255)]
    public void Out_of_range_values_are_flagged(int value)
    {
        var a = Win32PrioritySeparationAdvisor.Advise(value);
        Assert.Equal(Win32PrioritySeparationVerdict.OutOfRange, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_representative_values()
    {
        foreach (var value in new[] { -1, 0, 21, 24, 38, 41, 42, 63, 64, 255 })
        {
            var advice = Win32PrioritySeparationAdvisor.Advise(value).Advice;
            Assert.False(string.IsNullOrWhiteSpace(advice));
            Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
        }
    }
}
