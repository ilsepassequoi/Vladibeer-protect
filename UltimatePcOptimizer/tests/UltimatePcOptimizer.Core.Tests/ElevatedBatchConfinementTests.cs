using System;
using System.Collections.Generic;
using System.Linq;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ElevatedBatchConfinementTests
{
    private static ElevatedChangeRequest Reg(string target) => new("r", ChangeKind.RegistryValue, target, "1", target);
    private static ElevatedChangeRequest Svc(string target) => new("s", ChangeKind.ServiceStartType, target, "Manual", "b-" + target);
    private static ElevatedChangeRequest Task(string target) => new("t", ChangeKind.ScheduledTaskEnabled, target, "Disabled", "b-task");
    private static ElevatedChangeRequest Startup(string target) => new("u", ChangeKind.StartupItemEnabled, target, "Disabled", "b-startup");
    private static ElevatedChangeRequest Power(string target) => new("p", ChangeKind.PowerPlan, target, "active", "b-power");
    private static ElevatedChangeRequest OfKind(ChangeKind kind) => new("x", kind, "target", "v", "b");

    private static ElevatedBatchRequest Batch(params ElevatedChangeRequest[] ops) => new(Guid.NewGuid(), ops);

    // La seule écriture de registre élevée sanctionnée par défaut (HAGS).
    private const string HagsTarget = @"HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers\HwSchMode";

    [Fact]
    public void Default_lists_refuse_every_kind_except_the_sanctioned_registry_target()
    {
        var batch = Batch(Reg(HagsTarget), Svc("SysMain"), Task(@"\X\Y"), Startup("Spotify"), Power("plan"));
        var screen = ElevatedBatchConfinement.Screen(batch);

        Assert.Single(screen.Accepted);                               // seul le registre HAGS (liste par défaut non vide)
        Assert.Equal(ChangeKind.RegistryValue, screen.Accepted[0].Kind);
        Assert.Equal(4, screen.Refused.Count);                        // service / tâche / démarrage / alimentation
    }

    [Fact]
    public void Every_known_change_kind_is_covered_by_a_guard()
    {
        // Invariant de couverture totale : aucun ChangeKind connu ne doit tomber dans « type inconnu ».
        foreach (ChangeKind kind in Enum.GetValues(typeof(ChangeKind)))
        {
            var screen = ElevatedBatchConfinement.Screen(Batch(OfKind(kind)));
            Assert.NotEqual(ElevatedScreenDecision.RefuseUnknownChangeKind, screen.Screens[0].Decision);
        }
    }

    [Fact]
    public void An_unmapped_change_kind_is_refused_by_default()
    {
        var screen = ElevatedBatchConfinement.Screen(Batch(OfKind((ChangeKind)999)));
        Assert.Single(screen.Refused);
        Assert.Equal(ElevatedScreenDecision.RefuseUnknownChangeKind, screen.Screens[0].Decision);
    }

    [Fact]
    public void Each_kind_is_accepted_when_its_own_list_sanctions_it()
    {
        var batch = Batch(Reg(HagsTarget), Svc("SysMain"), Task(@"\X\Y"), Startup("Spotify"), Power("plan-guid"));
        var screen = ElevatedBatchConfinement.Screen(batch,
            sanctionedRegistryKeys: new[] { HagsTarget },
            sanctionedServices: new[] { "SysMain" },
            sanctionedScheduledTasks: new[] { @"\X\Y" },
            sanctionedStartupItems: new[] { "Spotify" },
            sanctionedPowerPlans: new[] { "plan-guid" });

        Assert.True(screen.AllAccepted);
        Assert.Equal(5, screen.Accepted.Count);
    }

    [Fact]
    public void Each_op_is_judged_by_its_own_kinds_guard_not_a_neighbours()
    {
        // Liste service fournie, liste registre VIDE : le service passe, le registre est refusé par SA garde.
        var batch = Batch(Reg(HagsTarget), Svc("SysMain"));
        var screen = ElevatedBatchConfinement.Screen(batch,
            sanctionedRegistryKeys: Array.Empty<string>(),
            sanctionedServices: new[] { "SysMain" },
            sanctionedScheduledTasks: Array.Empty<string>(),
            sanctionedStartupItems: Array.Empty<string>(),
            sanctionedPowerPlans: Array.Empty<string>());

        var regScreen = screen.Screens.Single(s => s.Operation.Kind == ChangeKind.RegistryValue);
        var svcScreen = screen.Screens.Single(s => s.Operation.Kind == ChangeKind.ServiceStartType);
        Assert.Equal(ElevatedScreenDecision.RefuseUnsanctionedRegistryKey, regScreen.Decision);
        Assert.Equal(ElevatedScreenDecision.Accept, svcScreen.Decision);
    }

    [Fact]
    public void Confine_default_keeps_only_accepted_and_preserves_session_and_schema()
    {
        var batch = Batch(Reg(HagsTarget), Svc("SysMain"), Power("plan"));
        var confined = ElevatedBatchConfinement.Confine(batch);

        Assert.Single(confined.Operations);                           // seul le registre HAGS survit par défaut
        Assert.Equal(ChangeKind.RegistryValue, confined.Operations[0].Kind);
        Assert.Equal(batch.SessionId, confined.SessionId);
        Assert.Equal(batch.Schema, confined.Schema);
    }

    [Fact]
    public void Confine_with_lists_preserves_session_and_schema()
    {
        var batch = Batch(Svc("SysMain"), Svc("Evil"));
        var confined = ElevatedBatchConfinement.Confine(batch,
            sanctionedRegistryKeys: Array.Empty<string>(),
            sanctionedServices: new[] { "SysMain" },
            sanctionedScheduledTasks: Array.Empty<string>(),
            sanctionedStartupItems: Array.Empty<string>(),
            sanctionedPowerPlans: Array.Empty<string>());

        Assert.Single(confined.Operations);
        Assert.Equal("SysMain", confined.Operations[0].Target);
        Assert.Equal(batch.SessionId, confined.SessionId);
        Assert.Equal(batch.Schema, confined.Schema);
    }

    [Fact]
    public void Empty_batch_yields_empty_screen()
    {
        var screen = ElevatedBatchConfinement.Screen(Batch());
        Assert.Empty(screen.Accepted);
        Assert.Empty(screen.Refused);
        Assert.True(screen.AllAccepted);
    }
}
