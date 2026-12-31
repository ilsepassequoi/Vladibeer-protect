using System;
using System.Collections.Generic;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ServiceDemotionGateTests
{
    private static ServiceEntry Svc(
        string name, ServiceOwner owner, string startType = "Auto", string status = "Running",
        params string[] dependsOn)
        => new(name, name + " (affichage)", status, startType, null, dependsOn, owner);

    private static ServiceDemotionVerdict Eval(ServiceEntry s, params ServiceEntry[] all)
    {
        var list = new List<ServiceEntry>(all);
        if (list.Count == 0) list.Add(s);
        return ServiceDemotionGate.EvaluateDemotion(s, list);
    }

    [Fact]
    public void Third_party_auto_service_may_be_demoted()
    {
        var s = Svc("VendorUpdater", ServiceOwner.ThirdParty, "Auto");
        var v = Eval(s, s);
        Assert.Equal(ServiceDemotionDecision.Allowed, v.Decision);
        Assert.Equal(ServiceDemotionReason.Ok, v.Reason);
        Assert.False(v.HasEnabledDependents);
    }

    [Theory]
    [InlineData(ServiceOwner.Microsoft)]
    [InlineData(ServiceOwner.Driver)]
    [InlineData(ServiceOwner.Security)]
    public void Protected_owners_are_never_demoted(ServiceOwner owner)
    {
        var s = Svc("CoreThing", owner, "Auto");
        var v = Eval(s, s);
        Assert.Equal(ServiceDemotionDecision.Refused, v.Decision);
        Assert.Equal(ServiceDemotionReason.ProtectedOwner, v.Reason);
    }

    [Fact]
    public void Unknown_owner_is_refused_out_of_caution()
    {
        var s = Svc("Mystery", ServiceOwner.Unknown, "Auto");
        var v = Eval(s, s);
        Assert.Equal(ServiceDemotionDecision.Refused, v.Decision);
        Assert.Equal(ServiceDemotionReason.UnknownOwner, v.Reason);
    }

    [Theory]
    [InlineData("Boot")]
    [InlineData("System")]
    public void Boot_or_system_start_is_never_demoted(string startType)
    {
        var s = Svc("LowLevel", ServiceOwner.ThirdParty, startType);
        var v = Eval(s, s);
        Assert.Equal(ServiceDemotionDecision.Refused, v.Decision);
        Assert.Equal(ServiceDemotionReason.BootCritical, v.Reason);
    }

    [Theory]
    [InlineData("Manual")]
    [InlineData("Disabled")]
    public void A_service_not_on_auto_has_nothing_to_demote(string startType)
    {
        var s = Svc("AlreadyManual", ServiceOwner.ThirdParty, startType);
        var v = Eval(s, s);
        Assert.Equal(ServiceDemotionDecision.Refused, v.Decision);
        Assert.Equal(ServiceDemotionReason.NotAutoStart, v.Reason);
    }

    [Fact]
    public void Automatic_delayed_start_counts_as_auto()
    {
        var s = Svc("Delayed", ServiceOwner.ThirdParty, "Auto (Delayed Start)");
        var v = Eval(s, s);
        Assert.Equal(ServiceDemotionDecision.Allowed, v.Decision);
    }

    [Fact]
    public void Enabled_dependent_is_flagged_but_still_allowed()
    {
        var target = Svc("BaseSvc", ServiceOwner.ThirdParty, "Auto");
        var dependent = Svc("AppSvc", ServiceOwner.ThirdParty, "Auto", "Running", "BaseSvc");
        var v = Eval(target, target, dependent);
        Assert.Equal(ServiceDemotionDecision.Allowed, v.Decision);
        Assert.True(v.HasEnabledDependents);
        Assert.Contains("dépendent", v.Explanation);
    }

    [Fact]
    public void A_disabled_dependent_does_not_count()
    {
        var target = Svc("BaseSvc", ServiceOwner.ThirdParty, "Auto");
        var dependent = Svc("AppSvc", ServiceOwner.ThirdParty, "Disabled", "Stopped", "BaseSvc");
        var v = Eval(target, target, dependent);
        Assert.Equal(ServiceDemotionDecision.Allowed, v.Decision);
        Assert.False(v.HasEnabledDependents);
    }

    [Fact]
    public void Dependent_matching_ignores_case()
    {
        var target = Svc("BaseSvc", ServiceOwner.ThirdParty, "Auto");
        var dependent = Svc("AppSvc", ServiceOwner.ThirdParty, "Manual", "Stopped", "basesvc");
        var v = Eval(target, target, dependent);
        Assert.True(v.HasEnabledDependents);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        var s = Svc("X", ServiceOwner.ThirdParty);
        Assert.Throws<ArgumentNullException>(() => ServiceDemotionGate.EvaluateDemotion(null!, new List<ServiceEntry>()));
        Assert.Throws<ArgumentNullException>(() => ServiceDemotionGate.EvaluateDemotion(s, null!));
    }
}
