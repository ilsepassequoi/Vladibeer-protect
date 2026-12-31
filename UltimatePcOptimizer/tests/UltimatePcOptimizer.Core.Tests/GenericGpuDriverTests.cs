using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using UltimatePcOptimizer.Core.Rules.Catalog;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class GenericGpuDriverTests
{
    private static GpuInfo Gpu(string vendor, string model) => new()
    {
        Manufacturer = Build.Val(vendor),
        Model = Build.Val(model),
        VideoMemoryBytes = Build.Missing<long>(),
        DriverVersion = Build.Missing<string>(),
        DriverDate = Build.Missing<DateTimeOffset>(),
    };

    [Theory]
    [InlineData("Microsoft", "Microsoft Basic Display Adapter", true)]
    [InlineData("(Standard display types)", "Standard VGA Graphics Adapter", true)]
    [InlineData("NVIDIA", "GeForce RTX 4070", false)]
    [InlineData("Intel", "Intel Arc A770", false)]
    public void Detects_generic_markers(string vendor, string model, bool expected)
        => Assert.Equal(expected, GenericGpuDriverRule.IsGeneric(Gpu(vendor, model)));

    [Fact]
    public void Flags_generic_and_is_guided()
    {
        var inv = Build.Inventory(gpus: new[] { Gpu("Microsoft", "Microsoft Basic Display Adapter") });
        var r = new GenericGpuDriverRule().Evaluate(new RuleContext(inv, UsageScenario.General));
        Assert.True(r.Applicable);
        Assert.Equal(FindingStatus.Confirmed, r.Finding!.Status);
        Assert.Null(r.Recommendation!.Change); // guided, never auto-installs
        Assert.True(r.Recommendation.RequiresReboot);
    }

    [Fact]
    public void Skips_with_real_gpu()
        => Assert.False(new GenericGpuDriverRule()
            .Evaluate(new RuleContext(Build.Inventory(gpus: new[] { Gpu("NVIDIA", "RTX 4070") }), UsageScenario.General))
            .Applicable);
}
