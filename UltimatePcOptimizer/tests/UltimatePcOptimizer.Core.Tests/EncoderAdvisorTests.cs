using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Rules;
using UltimatePcOptimizer.Core.Rules.Catalog;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class EncoderAdvisorTests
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
    [InlineData("NVIDIA", "GeForce RTX 4070", "NVENC")]
    [InlineData("Advanced Micro Devices, Inc.", "AMD Radeon RX 7800", "AMF (AMD)")]
    [InlineData("Intel Corporation", "Intel Arc A770", "Quick Sync (QSV)")]
    public void HardwareEncoder_maps_vendor(string vendor, string model, string expected)
        => Assert.Equal(expected, EncoderAdvisorRule.HardwareEncoderFor(Gpu(vendor, model)));

    private static HardwareInventory Inv(bool obs, params GpuInfo[] gpus) => Build.Inventory(gpus: gpus) with
    {
        StreamingTools = obs
            ? new[] { new StreamingToolInfo("obs", "OBS Studio", true, "t") }
            : System.Array.Empty<StreamingToolInfo>()
    };

    [Fact]
    public void Advises_nvenc_for_streaming_with_nvidia()
    {
        var r = new EncoderAdvisorRule().Evaluate(
            new RuleContext(Inv(true, Gpu("NVIDIA", "RTX 4070")), UsageScenario.Streaming));
        Assert.True(r.Applicable);
        Assert.Contains("NVENC", r.Recommendation!.Title);
        Assert.Null(r.Recommendation.Change); // guided
    }

    [Fact]
    public void Skips_without_streaming_tool()
        => Assert.False(new EncoderAdvisorRule()
            .Evaluate(new RuleContext(Inv(false, Gpu("NVIDIA", "RTX 4070")), UsageScenario.Streaming)).Applicable);

    [Fact]
    public void Skips_for_competitive_scenario()
        => Assert.False(new EncoderAdvisorRule()
            .Evaluate(new RuleContext(Inv(true, Gpu("NVIDIA", "RTX 4070")), UsageScenario.Competitive)).Applicable);
}
