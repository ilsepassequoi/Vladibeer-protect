using System;
using System.Collections.Generic;
using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ServiceDependencyGraphTests
{
    private static ServiceEntry Svc(string name, params string[] dependsOn) =>
        new(name, name + " (display)", "Running", "Auto", null, dependsOn, ServiceOwner.ThirdParty);

    private static ServiceImpact Analyze(string target, params ServiceEntry[] services) =>
        ServiceDependencyGraph.Analyze(services, target);

    [Fact]
    public void Direct_dependency_is_reported()
    {
        var r = Analyze("A", Svc("A", "B"), Svc("B"));
        Assert.True(r.Known);
        Assert.Contains("B", r.Dependencies);
    }

    [Fact]
    public void Transitive_dependencies_are_followed()
    {
        var r = Analyze("A", Svc("A", "B"), Svc("B", "C"), Svc("C"));
        Assert.Equal(new[] { "B", "C" }, r.Dependencies);
    }

    [Fact]
    public void Direct_dependent_is_reported()
    {
        var r = Analyze("A", Svc("A"), Svc("B", "A"));
        Assert.Contains("B", r.Dependents);
    }

    [Fact]
    public void Transitive_dependents_are_followed()
    {
        // C depends on B, B depends on A → stopping A breaks B and C.
        var r = Analyze("A", Svc("A"), Svc("B", "A"), Svc("C", "B"));
        Assert.Equal(new[] { "B", "C" }, r.Dependents);
    }

    [Fact]
    public void An_unknown_service_can_still_have_dependents()
    {
        // "Ghost" is not in the inventory, but B declares a dependency on it.
        var r = Analyze("Ghost", Svc("B", "Ghost"));
        Assert.False(r.Known);
        Assert.Empty(r.Dependencies);
        Assert.Contains("B", r.Dependents);
    }

    [Fact]
    public void A_cycle_does_not_loop_forever()
    {
        var r = Analyze("A", Svc("A", "B"), Svc("B", "A"));
        Assert.Contains("B", r.Dependencies);
        Assert.DoesNotContain("A", r.Dependencies);  // never itself
        Assert.Contains("B", r.Dependents);
        Assert.DoesNotContain("A", r.Dependents);
    }

    [Fact]
    public void Matching_is_case_insensitive()
    {
        var r = Analyze("a", Svc("A", "b"), Svc("B"));
        Assert.True(r.Known);
        Assert.Contains("b", r.Dependencies);
    }

    [Fact]
    public void A_declared_dependency_absent_from_inventory_is_a_leaf()
    {
        var r = Analyze("A", Svc("A", "ExternalDrv"));
        Assert.Contains("ExternalDrv", r.Dependencies);  // reported though not detailed
    }

    [Fact]
    public void Output_is_sorted_and_deterministic()
    {
        var r = Analyze("A", Svc("A", "Zebra", "Alpha", "Mango"), Svc("Zebra"), Svc("Alpha"), Svc("Mango"));
        Assert.Equal(new[] { "Alpha", "Mango", "Zebra" }, r.Dependencies);
    }

    [Fact]
    public void Empty_inventory_yields_empty_known_false()
    {
        var r = ServiceDependencyGraph.Analyze(Array.Empty<ServiceEntry>(), "A");
        Assert.False(r.Known);
        Assert.Empty(r.Dependencies);
        Assert.Empty(r.Dependents);
    }

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<ArgumentNullException>(() => ServiceDependencyGraph.Analyze(null!, "A"));
        Assert.Throws<ArgumentNullException>(
            () => ServiceDependencyGraph.Analyze(Array.Empty<ServiceEntry>(), null!));
    }
}
