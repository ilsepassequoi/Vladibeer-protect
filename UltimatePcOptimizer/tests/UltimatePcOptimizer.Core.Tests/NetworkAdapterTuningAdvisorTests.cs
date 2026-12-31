using System;
using System.Collections.Generic;
using System.Linq;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Rules;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class NetworkAdapterTuningAdvisorTests
{
    private static AdapterTuningItem Item(AdapterTuningAdvice a, AdapterPropertyKind k)
        => a.Items.Single(i => i.Kind == k);

    [Fact]
    public void Power_saving_on_is_turned_off_for_competitive()
    {
        var a = NetworkAdapterTuningAdvisor.Advise(
            new[] { new AdapterPropertyState(AdapterPropertyKind.EnergyEfficientEthernet, true) },
            UsageScenario.Competitive);

        Assert.Equal(AdapterTuningAction.TurnOff, Item(a, AdapterPropertyKind.EnergyEfficientEthernet).Action);
        Assert.Contains("1 réglage", a.Summary);
    }

    [Fact]
    public void Power_saving_on_is_optional_for_general_use()
    {
        var a = NetworkAdapterTuningAdvisor.Advise(
            new[] { new AdapterPropertyState(AdapterPropertyKind.GreenEthernet, true) },
            UsageScenario.General);

        Assert.Equal(AdapterTuningAction.LeaveAsIs, Item(a, AdapterPropertyKind.GreenEthernet).Action);
        Assert.Contains("optionnel", Item(a, AdapterPropertyKind.GreenEthernet).Note);
    }

    [Fact]
    public void Power_saving_already_off_needs_nothing()
    {
        var a = NetworkAdapterTuningAdvisor.Advise(
            new[] { new AdapterPropertyState(AdapterPropertyKind.SelectiveSuspend, false) },
            UsageScenario.Competitive);

        Assert.Equal(AdapterTuningAction.LeaveAsIs, Item(a, AdapterPropertyKind.SelectiveSuspend).Action);
        Assert.Contains("déjà désactivé", Item(a, AdapterPropertyKind.SelectiveSuspend).Note);
    }

    [Theory]
    [InlineData(AdapterPropertyKind.InterruptModeration)]
    [InlineData(AdapterPropertyKind.FlowControl)]
    public void Real_tradeoffs_are_never_flipped_blindly(AdapterPropertyKind kind)
    {
        foreach (var scenario in new[] { UsageScenario.Competitive, UsageScenario.General, UsageScenario.Streaming })
        {
            var a = NetworkAdapterTuningAdvisor.Advise(
                new[] { new AdapterPropertyState(kind, true) }, scenario);
            Assert.Equal(AdapterTuningAction.LeaveAsIs, Item(a, kind).Action);
            Assert.Contains("compromis", Item(a, kind).Note);
        }
    }

    [Fact]
    public void Counts_only_the_power_saving_turn_offs_in_the_summary()
    {
        var a = NetworkAdapterTuningAdvisor.Advise(new[]
        {
            new AdapterPropertyState(AdapterPropertyKind.EnergyEfficientEthernet, true), // off
            new AdapterPropertyState(AdapterPropertyKind.GreenEthernet, true),           // off
            new AdapterPropertyState(AdapterPropertyKind.InterruptModeration, true),     // compromis -> laissé
            new AdapterPropertyState(AdapterPropertyKind.SelectiveSuspend, false),       // déjà off
        }, UsageScenario.Mixed);

        Assert.Equal(2, a.Items.Count(i => i.Action == AdapterTuningAction.TurnOff));
        Assert.Contains("2 réglage", a.Summary);
    }

    [Fact]
    public void No_power_saving_change_gives_a_clean_summary()
    {
        var a = NetworkAdapterTuningAdvisor.Advise(
            new[] { new AdapterPropertyState(AdapterPropertyKind.FlowControl, true) },
            UsageScenario.Competitive);

        Assert.Contains("Aucun réglage d'économie d'énergie", a.Summary);
    }

    [Fact]
    public void Empty_input_is_handled()
    {
        var a = NetworkAdapterTuningAdvisor.Advise(Array.Empty<AdapterPropertyState>(), UsageScenario.Competitive);
        Assert.Empty(a.Items);
    }

    [Fact]
    public void Null_input_throws()
        => Assert.Throws<ArgumentNullException>(
            () => NetworkAdapterTuningAdvisor.Advise(null!, UsageScenario.Competitive));

    [Fact]
    public void Never_promises_game_fps()
    {
        var all = Enum.GetValues<AdapterPropertyKind>()
            .Select(k => new AdapterPropertyState(k, true)).ToArray();
        foreach (var scenario in Enum.GetValues<UsageScenario>())
        {
            var a = NetworkAdapterTuningAdvisor.Advise(all, scenario);
            Assert.False(FpsClaimDetector.ContainsClaim(a.Summary), a.Summary);
            foreach (var item in a.Items)
                Assert.False(FpsClaimDetector.ContainsClaim(item.Note), item.Note);
        }
    }
}
