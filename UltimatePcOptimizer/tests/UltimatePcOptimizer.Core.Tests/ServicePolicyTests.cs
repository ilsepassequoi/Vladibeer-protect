using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using UltimatePcOptimizer.Core.Rules.Catalog;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class ServicePolicyTests
{
    private static ServiceEntry Svc(string name, string status, string start, ServiceOwner owner) =>
        new(name, name, status, start, null, Array.Empty<string>(), owner);

    [Fact]
    public void Flags_thirdparty_auto_stopped()
    {
        var s = Svc("Updater", "Stopped", "Auto", ServiceOwner.ThirdParty);
        Assert.True(ServicePolicyRule.IsReviewCandidate(s));
    }

    [Theory]
    [InlineData("Running", "Auto", ServiceOwner.ThirdParty)]   // running -> not a candidate
    [InlineData("Stopped", "Manual", ServiceOwner.ThirdParty)] // manual -> not a candidate
    [InlineData("Stopped", "Auto", ServiceOwner.Microsoft)]    // Microsoft -> never
    [InlineData("Stopped", "Auto", ServiceOwner.Security)]     // security -> never
    [InlineData("Stopped", "Auto", ServiceOwner.Driver)]       // driver -> never
    public void Does_not_flag(string status, string start, ServiceOwner owner)
        => Assert.False(ServicePolicyRule.IsReviewCandidate(Svc("X", status, start, owner)));

    [Fact]
    public void Rule_is_guided_only_and_medium_risk()
    {
        var inv = Build.Inventory() with
        {
            Services = new[]
            {
                Svc("LeftoverUpdater", "Stopped", "Auto", ServiceOwner.ThirdParty),
                Svc("WinDefend", "Running", "Auto", ServiceOwner.Security),
            }
        };
        var r = new ServicePolicyRule().Evaluate(new RuleContext(inv, UsageScenario.General));
        Assert.True(r.Applicable);
        Assert.Null(r.Recommendation!.Change);              // never auto-disables
        Assert.Equal(RiskLevel.Medium, r.Recommendation.Risk);
        Assert.True(r.Recommendation.RequiresElevation);
    }

    [Fact]
    public void Rule_skips_when_no_candidates()
    {
        var inv = Build.Inventory() with
        {
            Services = new[] { Svc("WinDefend", "Running", "Auto", ServiceOwner.Security) }
        };
        Assert.False(new ServicePolicyRule().Evaluate(new RuleContext(inv, UsageScenario.General)).Applicable);
    }
}
