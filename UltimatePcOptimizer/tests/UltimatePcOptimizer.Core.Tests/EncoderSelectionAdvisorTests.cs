using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class EncoderSelectionAdvisorTests
{
    [Fact]
    public void Single_pc_tight_cpu_on_x264_switches_to_hardware()
    {
        var a = EncoderSelectionAdvisor.Advise(hardwareEncoderAvailable: true, currentlyUsingSoftwareX264: true,
            cpuTightDuringGameplay: true, dedicatedStreamingSetup: false);
        Assert.Equal(EncoderSelectionVerdict.SwitchToHardwareEncoder, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void X264_with_cpu_headroom_is_a_deliberate_choice()
    {
        var a = EncoderSelectionAdvisor.Advise(hardwareEncoderAvailable: true, currentlyUsingSoftwareX264: true,
            cpuTightDuringGameplay: false, dedicatedStreamingSetup: false);
        Assert.Equal(EncoderSelectionVerdict.SoftwareDeliberateChoiceOk, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void X264_on_dedicated_setup_is_a_deliberate_choice_even_if_cpu_tight()
    {
        var a = EncoderSelectionAdvisor.Advise(hardwareEncoderAvailable: true, currentlyUsingSoftwareX264: true,
            cpuTightDuringGameplay: true, dedicatedStreamingSetup: true);
        Assert.Equal(EncoderSelectionVerdict.SoftwareDeliberateChoiceOk, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Already_on_hardware_is_kept()
    {
        foreach (var cpuTight in new[] { true, false })
            foreach (var dedicated in new[] { true, false })
            {
                var a = EncoderSelectionAdvisor.Advise(hardwareEncoderAvailable: true, currentlyUsingSoftwareX264: false,
                    cpuTightDuringGameplay: cpuTight, dedicatedStreamingSetup: dedicated);
                Assert.Equal(EncoderSelectionVerdict.HardwareEncoderGoodChoice, a.Verdict);
                Assert.False(a.ChangeSuggested);
            }
    }

    [Fact]
    public void No_hardware_tight_cpu_cannot_change_engine_points_elsewhere()
    {
        var a = EncoderSelectionAdvisor.Advise(hardwareEncoderAvailable: false, currentlyUsingSoftwareX264: true,
            cpuTightDuringGameplay: true, dedicatedStreamingSetup: false);
        Assert.Equal(EncoderSelectionVerdict.SoftwareOnlyManageCpuLoad, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void No_hardware_with_capacity_is_adequate()
    {
        var a = EncoderSelectionAdvisor.Advise(hardwareEncoderAvailable: false, currentlyUsingSoftwareX264: true,
            cpuTightDuringGameplay: false, dedicatedStreamingSetup: false);
        Assert.Equal(EncoderSelectionVerdict.SoftwareOnlyAdequate, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Only_switch_to_hardware_is_ever_flagged_and_never_promises_fps()
    {
        foreach (var hw in new[] { true, false })
            foreach (var x264 in new[] { true, false })
                foreach (var tight in new[] { true, false })
                    foreach (var dedicated in new[] { true, false })
                    {
                        var a = EncoderSelectionAdvisor.Advise(hw, x264, tight, dedicated);
                        bool expectChange = hw && x264 && tight && !dedicated;
                        Assert.Equal(expectChange, a.ChangeSuggested);
                        Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                        Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                    }
    }
}
