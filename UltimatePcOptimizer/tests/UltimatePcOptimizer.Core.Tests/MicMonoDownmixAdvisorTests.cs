using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MicMonoDownmixAdvisorTests
{
    [Fact]
    public void Already_mono_is_good()
    {
        foreach (var stereoSource in new[] { true, false })
            foreach (var imbalanced in new[] { true, false })
            {
                var a = MicMonoDownmixAdvisor.Advise(micCapturedInStereo: false, genuinelyStereoSource: stereoSource, voiceOffCenterOrImbalanced: imbalanced);
                Assert.Equal(MicMonoDownmixVerdict.AlreadyMonoGood, a.Verdict);
                Assert.False(a.ChangeSuggested);
            }
    }

    [Fact]
    public void Stereo_voice_mic_is_downmixed()
    {
        var a = MicMonoDownmixAdvisor.Advise(micCapturedInStereo: true, genuinelyStereoSource: false, voiceOffCenterOrImbalanced: false);
        Assert.Equal(MicMonoDownmixVerdict.DownmixToMono, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Stereo_voice_mic_imbalanced_still_downmix_notes_symptom()
    {
        var a = MicMonoDownmixAdvisor.Advise(micCapturedInStereo: true, genuinelyStereoSource: false, voiceOffCenterOrImbalanced: true);
        Assert.Equal(MicMonoDownmixVerdict.DownmixToMono, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("tire d'un côté", a.Advice);
    }

    [Fact]
    public void Genuine_stereo_imbalanced_points_to_routing_not_downmix()
    {
        var a = MicMonoDownmixAdvisor.Advise(micCapturedInStereo: true, genuinelyStereoSource: true, voiceOffCenterOrImbalanced: true);
        Assert.Equal(MicMonoDownmixVerdict.StereoImbalancedCheckRouting, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Genuine_stereo_balanced_is_kept()
    {
        var a = MicMonoDownmixAdvisor.Advise(micCapturedInStereo: true, genuinelyStereoSource: true, voiceOffCenterOrImbalanced: false);
        Assert.Equal(MicMonoDownmixVerdict.StereoSourceKeep, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Only_stereo_voice_mic_is_flagged_and_never_promises_fps()
    {
        foreach (var stereo in new[] { true, false })
            foreach (var genuineStereo in new[] { true, false })
                foreach (var imbalanced in new[] { true, false })
                {
                    var a = MicMonoDownmixAdvisor.Advise(stereo, genuineStereo, imbalanced);
                    bool expectChange = stereo && !genuineStereo;
                    Assert.Equal(expectChange, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
