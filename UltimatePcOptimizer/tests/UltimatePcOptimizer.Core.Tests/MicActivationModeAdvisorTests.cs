using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class MicActivationModeAdvisorTests
{
    [Fact]
    public void Vad_with_concern_and_spare_key_suggests_ptt()
    {
        var a = MicActivationModeAdvisor.Advise(voiceActivated: true, privacyOrNoiseConcern: true, canSparePushToTalkKey: true);
        Assert.Equal(MicActivationModeVerdict.ConsiderPushToTalkForPrivacy, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Vad_with_concern_but_hands_full_tightens_threshold()
    {
        var a = MicActivationModeAdvisor.Advise(voiceActivated: true, privacyOrNoiseConcern: true, canSparePushToTalkKey: false);
        Assert.Equal(MicActivationModeVerdict.TightenVadThresholdHandsFull, a.Verdict);
        Assert.True(a.ChangeSuggested);
    }

    [Fact]
    public void Vad_without_concern_is_fine_hands_free()
    {
        foreach (var spareKey in new[] { true, false })
        {
            var a = MicActivationModeAdvisor.Advise(voiceActivated: true, privacyOrNoiseConcern: false, canSparePushToTalkKey: spareKey);
            Assert.Equal(MicActivationModeVerdict.VoiceActivationFineHandsFree, a.Verdict);
            Assert.False(a.ChangeSuggested);
        }
    }

    [Fact]
    public void Ptt_with_spare_key_is_kept()
    {
        foreach (var concern in new[] { true, false })
        {
            var a = MicActivationModeAdvisor.Advise(voiceActivated: false, privacyOrNoiseConcern: concern, canSparePushToTalkKey: true);
            Assert.Equal(MicActivationModeVerdict.PushToTalkPrivacyFine, a.Verdict);
            Assert.False(a.ChangeSuggested);
        }
    }

    [Fact]
    public void Ptt_without_spare_key_suggests_vad()
    {
        foreach (var concern in new[] { true, false })
        {
            var a = MicActivationModeAdvisor.Advise(voiceActivated: false, privacyOrNoiseConcern: concern, canSparePushToTalkKey: false);
            Assert.Equal(MicActivationModeVerdict.PttAwkwardConsiderVad, a.Verdict);
            Assert.True(a.ChangeSuggested);
        }
    }

    [Fact]
    public void Change_matches_expected_and_never_promises_fps()
    {
        foreach (var vad in new[] { true, false })
            foreach (var concern in new[] { true, false })
                foreach (var spareKey in new[] { true, false })
                {
                    var a = MicActivationModeAdvisor.Advise(vad, concern, spareKey);
                    bool expectChange = vad ? concern : !spareKey;
                    Assert.Equal(expectChange, a.ChangeSuggested);
                    Assert.False(string.IsNullOrWhiteSpace(a.Advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(a.Advice), $"Promesse de FPS : « {a.Advice} »");
                }
    }
}
