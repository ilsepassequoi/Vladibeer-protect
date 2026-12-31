using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class RegistryWriteTargetPolicyTests
{
    private const string GameDvr = @"HKCU\System\GameConfigStore";
    private static readonly string[] Allowed =
    {
        @"HKCU\System\GameConfigStore",
        @"HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers",
    };

    private static RegistryWriteDecision Eval(string target) =>
        RegistryWriteTargetPolicy.Evaluate(target, Allowed);

    [Fact]
    public void Writing_a_value_at_an_allowed_key_is_safe()
    {
        var d = Eval(@"HKCU\System\GameConfigStore\GameDVR_Enabled");
        Assert.Equal(RegistryWriteVerdict.SafeToWrite, d.Verdict);
        Assert.Equal(GameDvr, d.MatchedPrefix);
    }

    [Fact]
    public void The_allowed_key_itself_is_writable()
    {
        var d = Eval(@"HKCU\System\GameConfigStore");
        Assert.Equal(RegistryWriteVerdict.SafeToWrite, d.Verdict);
    }

    [Fact]
    public void A_key_outside_the_allowlist_is_refused()
    {
        var d = Eval(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Run");
        Assert.Equal(RegistryWriteVerdict.OutsideAllowedKeys, d.Verdict);
    }

    [Fact]
    public void Hive_aliases_are_recognized()
    {
        var d = Eval(@"HKEY_CURRENT_USER\System\GameConfigStore\GameDVR_Enabled");
        Assert.Equal(RegistryWriteVerdict.SafeToWrite, d.Verdict);
    }

    [Fact]
    public void Comparison_is_case_insensitive()
    {
        var d = Eval(@"hkcu\system\gameconfigstore\gamedvr_enabled");
        Assert.Equal(RegistryWriteVerdict.SafeToWrite, d.Verdict);
    }

    [Fact]
    public void Forward_slashes_are_tolerated()
    {
        var d = RegistryWriteTargetPolicy.Evaluate("HKCU/System/GameConfigStore/X", Allowed);
        Assert.Equal(RegistryWriteVerdict.SafeToWrite, d.Verdict);
    }

    [Fact]
    public void A_different_hive_is_outside()
    {
        // Même chemin relatif mais mauvaise ruche.
        var d = Eval(@"HKLM\System\GameConfigStore\X");
        Assert.Equal(RegistryWriteVerdict.OutsideAllowedKeys, d.Verdict);
    }

    [Fact]
    public void A_sibling_sharing_a_name_prefix_is_not_inside()
    {
        var d = Eval(@"HKCU\System\GameConfigStoreExtra\X");
        Assert.Equal(RegistryWriteVerdict.OutsideAllowedKeys, d.Verdict);
    }

    [Fact]
    public void An_unknown_hive_is_refused()
    {
        var d = Eval(@"BOGUS\System\GameConfigStore");
        Assert.Equal(RegistryWriteVerdict.UnknownHive, d.Verdict);
    }

    [Fact]
    public void A_bare_hive_is_malformed()
    {
        var d = Eval(@"HKCU");
        Assert.Equal(RegistryWriteVerdict.Malformed, d.Verdict);
    }

    [Fact]
    public void Matches_the_second_allowed_prefix()
    {
        var d = Eval(@"HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers\HwSchMode");
        Assert.Equal(RegistryWriteVerdict.SafeToWrite, d.Verdict);
        Assert.Equal(@"HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers", d.MatchedPrefix);
    }

    [Fact]
    public void A_prefix_reduced_to_a_bare_hive_throws()
        => Assert.Throws<ArgumentException>(
            () => RegistryWriteTargetPolicy.Evaluate(@"HKCU\System\GameConfigStore\X", new[] { @"HKLM" }));

    [Fact]
    public void A_prefix_with_an_unknown_hive_throws()
        => Assert.Throws<ArgumentException>(
            () => RegistryWriteTargetPolicy.Evaluate(@"HKCU\System\GameConfigStore\X", new[] { @"NOPE\Sub" }));

    [Fact]
    public void A_value_name_after_a_bar_separator_confines_only_the_key()
    {
        // « clé|nom_de_valeur » : le nom de valeur (ici un chemin avec des « \ ») ne doit pas
        // sortir la cible de la clé sanctionnée.
        var allowed = new[] { @"HKCU\Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers" };
        var d = RegistryWriteTargetPolicy.Evaluate(
            @"HKCU\Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers|C:\Games\x.exe", allowed);
        Assert.Equal(RegistryWriteVerdict.SafeToWrite, d.Verdict);
    }

    [Fact]
    public void A_bar_separated_key_outside_the_allowlist_is_still_refused()
    {
        var allowed = new[] { @"HKCU\Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers" };
        var d = RegistryWriteTargetPolicy.Evaluate(@"HKCU\Software\Evil\Layers|C:\Games\x.exe", allowed);
        Assert.Equal(RegistryWriteVerdict.OutsideAllowedKeys, d.Verdict);
    }

    [Fact]
    public void A_target_beginning_with_a_bar_has_no_key()
    {
        var d = Eval(@"|C:\Games\x.exe");
        Assert.Equal(RegistryWriteVerdict.UnknownHive, d.Verdict);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<ArgumentNullException>(() => RegistryWriteTargetPolicy.Evaluate(null!, Allowed));
        Assert.Throws<ArgumentNullException>(() => RegistryWriteTargetPolicy.Evaluate(@"HKCU\A\B", null!));
    }
}
