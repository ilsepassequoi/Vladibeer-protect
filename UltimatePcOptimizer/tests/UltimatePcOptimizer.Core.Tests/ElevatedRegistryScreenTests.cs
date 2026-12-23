using System;
using System.Linq;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ElevatedRegistryScreenTests
{
    private static ElevatedChangeRequest Reg(string target) =>
        new("RULE.reg", ChangeKind.RegistryValue, target, "1", target);

    private static ElevatedChangeRequest Svc() =>
        new("RULE.svc", ChangeKind.ServiceStartType, "SomeService", "Manual", "SomeService");

    private static ElevatedBatchRequest Batch(params ElevatedChangeRequest[] ops) =>
        new(Guid.NewGuid(), ops);

    // HAGS : la seule écriture de registre élevée (HKLM GraphicsDrivers), sanctionnée.
    private const string HagsTarget = @"HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers\HwSchMode";

    [Fact]
    public void A_sanctioned_registry_op_is_accepted()
    {
        var screen = ElevatedRegistryScreen.Screen(Batch(Reg(HagsTarget)));
        Assert.True(screen.AllAccepted);
        Assert.Single(screen.Accepted);
        Assert.Equal(ElevatedScreenDecision.Accept, screen.Screens[0].Decision);
        Assert.NotNull(screen.Screens[0].MatchedKey);
    }

    [Fact]
    public void An_unsanctioned_registry_op_is_refused()
    {
        var evil = @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        var screen = ElevatedRegistryScreen.Screen(Batch(Reg(evil)));
        Assert.False(screen.AllAccepted);
        Assert.Single(screen.Refused);
        Assert.Equal(ElevatedScreenDecision.RefuseUnsanctionedRegistryKey, screen.Screens[0].Decision);
    }

    [Fact]
    public void A_non_registry_op_passes_through_out_of_scope()
    {
        var screen = ElevatedRegistryScreen.Screen(Batch(Svc()));
        Assert.True(screen.AllAccepted);
        Assert.Single(screen.Accepted);
        Assert.Null(screen.Screens[0].MatchedKey);
        Assert.Contains("hors du périmètre", screen.Screens[0].Explanation, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_mixed_batch_is_partitioned()
    {
        var evil = @"HKCU\Software\Evil\Autostart";
        var screen = ElevatedRegistryScreen.Screen(Batch(Reg(HagsTarget), Reg(evil), Svc()));
        Assert.Equal(2, screen.Accepted.Count);  // HAGS + service
        Assert.Single(screen.Refused);           // evil registry key
        Assert.False(screen.AllAccepted);
        Assert.True(screen.AnyAccepted);
    }

    [Fact]
    public void An_empty_batch_accepts_vacuously()
    {
        var screen = ElevatedRegistryScreen.Screen(Batch());
        Assert.True(screen.AllAccepted);
        Assert.False(screen.AnyAccepted);
        Assert.Empty(screen.Screens);
    }

    [Fact]
    public void Confine_keeps_only_accepted_ops_and_preserves_identity()
    {
        var original = Batch(Reg(HagsTarget), Reg(@"HKLM\SOFTWARE\Evil\Run"), Svc());
        var safe = ElevatedRegistryScreen.Confine(original);

        Assert.Equal(2, safe.Operations.Count);
        Assert.DoesNotContain(safe.Operations, o => o.Target.Contains("Evil", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(original.SessionId, safe.SessionId);
        Assert.Equal(original.Schema, safe.Schema);
    }

    [Fact]
    public void Confine_on_all_sanctioned_keeps_everything()
    {
        var original = Batch(Reg(HagsTarget), Svc());
        var safe = ElevatedRegistryScreen.Confine(original);
        Assert.Equal(original.Operations.Count, safe.Operations.Count);
    }

    [Fact]
    public void A_custom_sanctioned_list_is_honored()
    {
        var key = @"HKCU\Software\Example\App";
        var screen = ElevatedRegistryScreen.Screen(
            Batch(Reg(key + @"\Setting"), Reg(@"HKCU\Software\Other\X")),
            new[] { key });
        Assert.Single(screen.Accepted);
        Assert.Single(screen.Refused);
    }

    [Fact]
    public void A_bar_separated_value_name_is_confined_on_the_key()
    {
        var layers = @"HKCU\Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers";
        var screen = ElevatedRegistryScreen.Screen(
            Batch(Reg(layers + @"|C:\Games\x.exe")), new[] { layers });
        Assert.True(screen.AllAccepted);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<ArgumentNullException>(() => ElevatedRegistryScreen.Screen(null!));
        Assert.Throws<ArgumentNullException>(() => ElevatedRegistryScreen.Screen(Batch(), null!));
    }
}
