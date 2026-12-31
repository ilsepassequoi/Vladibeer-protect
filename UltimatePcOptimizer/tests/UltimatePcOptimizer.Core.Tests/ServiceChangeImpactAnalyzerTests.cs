using System;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ServiceChangeImpactAnalyzerTests
{
    private static ServiceEntry Svc(
        string name, ServiceOwner owner = ServiceOwner.ThirdParty,
        string startType = "Auto", string[]? dependsOn = null) =>
        new(name, name + " (display)", "Running", startType, null,
            dependsOn ?? Array.Empty<string>(), owner);

    private static ServiceChangeImpact Analyze(ServiceEntry target, params ServiceEntry[] all) =>
        ServiceChangeImpactAnalyzer.Analyze(target, all);

    [Fact]
    public void Allowed_third_party_with_no_dependents()
    {
        var a = Svc("A");
        var r = Analyze(a, a);
        Assert.Equal(ServiceDemotionDecision.Allowed, r.Demotion.Decision);
        Assert.Empty(r.TransitiveDependents);
        Assert.Contains("autorisée", r.Summary, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Transitive_dependents_are_collected()
    {
        var a = Svc("A");
        var b = Svc("B", dependsOn: new[] { "A" });
        var c = Svc("C", dependsOn: new[] { "B" });
        var r = Analyze(a, a, b, c);
        Assert.Equal(new[] { "B", "C" }, r.TransitiveDependents);
    }

    [Fact]
    public void Disabled_dependents_are_excluded_from_enabled_set()
    {
        var a = Svc("A");
        var b = Svc("B", startType: "Disabled", dependsOn: new[] { "A" });
        var c = Svc("C", startType: "Auto", dependsOn: new[] { "A" });
        var r = Analyze(a, a, b, c);
        Assert.Contains("B", r.TransitiveDependents);           // still in the full set
        Assert.DoesNotContain("B", r.EnabledTransitiveDependents); // but not enabled
        Assert.Contains("C", r.EnabledTransitiveDependents);
    }

    [Fact]
    public void Microsoft_owner_is_refused_but_impact_still_computed()
    {
        var a = Svc("A", owner: ServiceOwner.Microsoft);
        var b = Svc("B", dependsOn: new[] { "A" });
        var r = Analyze(a, a, b);
        Assert.Equal(ServiceDemotionDecision.Refused, r.Demotion.Decision);
        Assert.Equal(ServiceDemotionReason.ProtectedOwner, r.Demotion.Reason);
        Assert.Contains("B", r.TransitiveDependents);
        Assert.Contains("refusée", r.Summary, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Unknown_owner_is_refused()
    {
        var a = Svc("A", owner: ServiceOwner.Unknown);
        var r = Analyze(a, a);
        Assert.Equal(ServiceDemotionDecision.Refused, r.Demotion.Decision);
        Assert.Equal(ServiceDemotionReason.UnknownOwner, r.Demotion.Reason);
    }

    [Fact]
    public void Transitive_dependencies_are_reported()
    {
        var a = Svc("A", dependsOn: new[] { "B" });
        var b = Svc("B", dependsOn: new[] { "C" });
        var c = Svc("C");
        var r = Analyze(a, a, b, c);
        Assert.Equal(new[] { "B", "C" }, r.TransitiveDependencies);
    }

    [Fact]
    public void Enabled_dependents_are_sorted()
    {
        var a = Svc("A");
        var z = Svc("Zeta", dependsOn: new[] { "A" });
        var m = Svc("Mu", dependsOn: new[] { "A" });
        var r = Analyze(a, a, z, m);
        Assert.Equal(new[] { "Mu", "Zeta" }, r.EnabledTransitiveDependents);
    }

    [Fact]
    public void Summary_reports_no_dependents_when_none()
    {
        var a = Svc("A");
        var r = Analyze(a, a);
        Assert.Contains("aucun service n'en dépend", r.Summary, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Summary_counts_enabled_subset()
    {
        var a = Svc("A");
        var b = Svc("B", startType: "Disabled", dependsOn: new[] { "A" });
        var c = Svc("C", startType: "Auto", dependsOn: new[] { "A" });
        var r = Analyze(a, a, b, c);
        // 2 transitive dependents, 1 enabled.
        Assert.Contains("2 service(s)", r.Summary);
        Assert.Contains("1 actuellement actif", r.Summary);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        var a = Svc("A");
        Assert.Throws<ArgumentNullException>(() => ServiceChangeImpactAnalyzer.Analyze(null!, new[] { a }));
        Assert.Throws<ArgumentNullException>(() => ServiceChangeImpactAnalyzer.Analyze(a, null!));
    }
}
