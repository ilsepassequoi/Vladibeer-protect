using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class IntegerScalingAdvisorTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void Native_is_not_applicable(bool integerDivisor, bool enabled)
    {
        var a = IntegerScalingAdvisor.Advise(runningBelowNativeResolution: false,
            resolutionIsIntegerDivisor: integerDivisor, integerScalingEnabled: enabled);
        Assert.Equal(IntegerScalingVerdict.NativeNotApplicable, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Below_native_non_integer_cannot_apply(bool enabled)
    {
        var a = IntegerScalingAdvisor.Advise(runningBelowNativeResolution: true,
            resolutionIsIntegerDivisor: false, integerScalingEnabled: enabled);
        Assert.Equal(IntegerScalingVerdict.BelowNativeNonIntegerCantApply, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("diviseur ENTIER", a.Advice);
    }

    [Fact]
    public void Integer_divisor_disabled_suggests_enabling()
    {
        var a = IntegerScalingAdvisor.Advise(runningBelowNativeResolution: true,
            resolutionIsIntegerDivisor: true, integerScalingEnabled: false);
        Assert.Equal(IntegerScalingVerdict.EnableForCrispImage, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("NETTE", a.Advice);
    }

    [Fact]
    public void Integer_divisor_enabled_is_fine()
    {
        var a = IntegerScalingAdvisor.Advise(runningBelowNativeResolution: true,
            resolutionIsIntegerDivisor: true, integerScalingEnabled: true);
        Assert.Equal(IntegerScalingVerdict.EnabledFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var below in new[] { true, false })
            foreach (var divisor in new[] { true, false })
                foreach (var enabled in new[] { true, false })
                {
                    var advice = IntegerScalingAdvisor.Advise(below, divisor, enabled).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
