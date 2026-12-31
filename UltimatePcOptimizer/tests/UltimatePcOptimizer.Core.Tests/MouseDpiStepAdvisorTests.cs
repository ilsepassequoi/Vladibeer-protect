using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MouseDpiStepAdvisorTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Modern_sensor_is_fine_at_any_step(bool nativeStep)
    {
        var a = MouseDpiStepAdvisor.Advise(modernSensor: true, dpiIsNativeStep: nativeStep);
        Assert.Equal(MouseDpiStepVerdict.ModernAnyStepFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
        Assert.Contains("placebo", a.Advice);
    }

    [Fact]
    public void Old_sensor_on_native_step_is_fine()
    {
        var a = MouseDpiStepAdvisor.Advise(modernSensor: false, dpiIsNativeStep: true);
        Assert.Equal(MouseDpiStepVerdict.OldSensorOnNativeStep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Old_sensor_off_native_step_suggests_moving_to_native()
    {
        var a = MouseDpiStepAdvisor.Advise(modernSensor: false, dpiIsNativeStep: false);
        Assert.Equal(MouseDpiStepVerdict.OldSensorOffNativeStep, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("palier natif", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var modern in new[] { true, false })
            foreach (var nativeStep in new[] { true, false })
            {
                var advice = MouseDpiStepAdvisor.Advise(modern, nativeStep).Advice;
                Assert.False(string.IsNullOrWhiteSpace(advice));
                Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
            }
    }
}
