using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using UltimatePcOptimizer.Core.Rules.Catalog;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class GpuDriverAgeTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 0, 0, 0, TimeSpan.Zero);

    private static HardwareInventory WithDriverDate(DateTimeOffset? driverDate)
    {
        var gpu = new GpuInfo
        {
            Manufacturer = Build.Val("NVIDIA"),
            Model = Build.Val("GeForce RTX 4070"),
            VideoMemoryBytes = Build.Missing<long>(),
            DriverVersion = Build.Val("551.23"),
            DriverDate = driverDate is { } d
                ? SourcedValue<DateTimeOffset>.From(d, "WMI", Now)
                : Build.Missing<DateTimeOffset>(),
        };
        return Build.Inventory(gpus: new[] { gpu }) with { CapturedAt = Now };
    }

    [Fact]
    public void Flags_driver_older_than_a_year()
    {
        var r = new GpuDriverAgeRule().Evaluate(
            new RuleContext(WithDriverDate(Now.AddDays(-400)), UsageScenario.General));
        Assert.True(r.Applicable);
        Assert.Null(r.Recommendation!.Change);          // guided, never auto-updates
        Assert.Contains("NVIDIA", r.Recommendation.Title);
    }

    [Fact]
    public void Skips_recent_driver()
        => Assert.False(new GpuDriverAgeRule()
            .Evaluate(new RuleContext(WithDriverDate(Now.AddDays(-30)), UsageScenario.General)).Applicable);

    [Fact]
    public void Skips_when_date_unavailable()
        => Assert.False(new GpuDriverAgeRule()
            .Evaluate(new RuleContext(WithDriverDate(null), UsageScenario.General)).Applicable);
}
