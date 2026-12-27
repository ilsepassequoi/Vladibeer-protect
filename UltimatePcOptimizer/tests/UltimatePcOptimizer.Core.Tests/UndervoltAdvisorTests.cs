using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class UndervoltAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Applied_but_untested_suggests_validation(bool throttling)
    {
        var a = UndervoltAdvisor.Advise(thermalThrottlingObserved: throttling,
            undervoltApplied: true, stabilityTested: false);
        Assert.Equal(UndervoltVerdict.AppliedUntestedValidate, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("stabilité", a.Advice);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Applied_and_tested_is_fine(bool throttling)
    {
        var a = UndervoltAdvisor.Advise(thermalThrottlingObserved: throttling,
            undervoltApplied: true, stabilityTested: true);
        Assert.Equal(UndervoltVerdict.AppliedValidatedFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Throttling_without_undervolt_considers_it()
    {
        var a = UndervoltAdvisor.Advise(thermalThrottlingObserved: true,
            undervoltApplied: false, stabilityTested: false);
        Assert.Equal(UndervoltVerdict.ThrottlingConsiderUndervolt, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("refroidissement", a.Advice);
    }

    [Fact]
    public void No_throttling_without_undervolt_is_optional()
    {
        var a = UndervoltAdvisor.Advise(thermalThrottlingObserved: false,
            undervoltApplied: false, stabilityTested: false);
        Assert.Equal(UndervoltVerdict.NoThrottlingOptional, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var throttling in new[] { true, false })
            foreach (var applied in new[] { true, false })
                foreach (var tested in new[] { true, false })
                {
                    var advice = UndervoltAdvisor.Advise(throttling, applied, tested).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
