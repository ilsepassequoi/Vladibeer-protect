using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class BufferbloatTests
{
    [Theory]
    [InlineData(20, 25, BufferbloatGrade.A)]   // +5
    [InlineData(20, 60, BufferbloatGrade.B)]   // +40
    [InlineData(20, 100, BufferbloatGrade.C)]  // +80
    [InlineData(20, 170, BufferbloatGrade.D)]  // +150
    [InlineData(20, 320, BufferbloatGrade.F)]  // +300
    public void Grade_maps_latency_increase(double idle, double loaded, BufferbloatGrade expected)
        => Assert.Equal(expected, BufferbloatGrader.Grade(idle, loaded).Grade);

    [Fact]
    public void Increase_never_negative()
    {
        var r = BufferbloatGrader.Grade(50, 40); // loaded lower than idle (noise)
        Assert.Equal(0, r.IncreaseMs);
        Assert.Equal(BufferbloatGrade.A, r.Grade);
    }

    [Fact]
    public void Finding_is_stability_concern_when_bad()
    {
        var f = NetworkAuditService.BuildBufferbloatFinding(BufferbloatGrader.Grade(20, 300));
        Assert.Equal("NET.BUFFERBLOAT", f.Id);
        Assert.Equal(FindingCategory.Stability, f.Category);
    }

    [Fact]
    public void Finding_is_informational_when_good()
    {
        var f = NetworkAuditService.BuildBufferbloatFinding(BufferbloatGrader.Grade(20, 25));
        Assert.Equal(FindingStatus.Normal, f.Status);
    }
}
