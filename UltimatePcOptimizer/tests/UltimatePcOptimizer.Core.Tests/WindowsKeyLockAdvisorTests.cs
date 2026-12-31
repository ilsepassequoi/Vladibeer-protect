using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class WindowsKeyLockAdvisorTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void Already_locked_is_fine_regardless_of_other_inputs(bool accidental, bool gameMode)
    {
        var a = WindowsKeyLockAdvisor.Advise(accidentalPressesOccur: accidental,
            gameModeLockAvailable: gameMode, lockEnabled: true);
        Assert.Equal(WindowsKeyLockVerdict.AlreadyLockedFine, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void No_accidental_press_is_optional(bool gameMode)
    {
        var a = WindowsKeyLockAdvisor.Advise(accidentalPressesOccur: false,
            gameModeLockAvailable: gameMode, lockEnabled: false);
        Assert.Equal(WindowsKeyLockVerdict.NoSymptomOptional, a.Verdict);
        Assert.False(a.ChangeSuggested);
    }

    [Fact]
    public void Accidental_press_with_keyboard_toggle_uses_game_mode()
    {
        var a = WindowsKeyLockAdvisor.Advise(accidentalPressesOccur: true,
            gameModeLockAvailable: true, lockEnabled: false);
        Assert.Equal(WindowsKeyLockVerdict.UseKeyboardGameMode, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("Mode Jeu", a.Advice);
    }

    [Fact]
    public void Accidental_press_without_toggle_falls_back_to_software_lock()
    {
        var a = WindowsKeyLockAdvisor.Advise(accidentalPressesOccur: true,
            gameModeLockAvailable: false, lockEnabled: false);
        Assert.Equal(WindowsKeyLockVerdict.SoftwareLockFallback, a.Verdict);
        Assert.True(a.ChangeSuggested);
        Assert.Contains("logiciel", a.Advice);
    }

    [Fact]
    public void Never_promises_fps_across_all_combinations()
    {
        foreach (var accidental in new[] { true, false })
            foreach (var gameMode in new[] { true, false })
                foreach (var locked in new[] { true, false })
                {
                    var advice = WindowsKeyLockAdvisor.Advise(accidental, gameMode, locked).Advice;
                    Assert.False(string.IsNullOrWhiteSpace(advice));
                    Assert.False(FpsClaimDetector.ContainsClaim(advice), $"Promesse de FPS : « {advice} »");
                }
    }
}
