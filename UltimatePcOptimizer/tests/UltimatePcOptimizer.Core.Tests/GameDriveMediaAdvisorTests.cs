using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class GameDriveMediaAdvisorTests
{
    [Theory]
    [InlineData("NVMe", DriveMediaClass.Nvme)]
    [InlineData("Samsung 990 NVMe SSD", DriveMediaClass.Nvme)]  // nvme prime sur ssd
    [InlineData("5", DriveMediaClass.Nvme)]                     // SCM
    [InlineData("SSD", DriveMediaClass.SolidState)]
    [InlineData("Solid State Drive", DriveMediaClass.SolidState)]
    [InlineData("4", DriveMediaClass.SolidState)]
    [InlineData("HDD", DriveMediaClass.HardDisk)]
    [InlineData("Hard disk", DriveMediaClass.HardDisk)]
    [InlineData("rotational", DriveMediaClass.HardDisk)]
    [InlineData("3", DriveMediaClass.HardDisk)]
    [InlineData("Unspecified", DriveMediaClass.Unknown)]
    [InlineData("0", DriveMediaClass.Unknown)]
    [InlineData("", DriveMediaClass.Unknown)]
    [InlineData(null, DriveMediaClass.Unknown)]
    public void Classifies_media(string? raw, DriveMediaClass expected)
        => Assert.Equal(expected, GameDriveMediaAdvisor.Classify(raw));

    [Theory]
    [InlineData("NVMe", GameDriveVerdict.Ideal)]
    [InlineData("SSD", GameDriveVerdict.Good)]
    [InlineData("HDD", GameDriveVerdict.UpgradeRecommended)]
    [InlineData("unspecified", GameDriveVerdict.Unknown)]
    public void Assess_verdict(string raw, GameDriveVerdict expected)
        => Assert.Equal(expected, GameDriveMediaAdvisor.Assess(raw).Verdict);

    [Fact]
    public void Hdd_advice_recommends_moving_games_to_an_ssd()
    {
        var a = GameDriveMediaAdvisor.Assess("HDD");
        Assert.Contains("SSD", a.Guidance);
        Assert.Contains("Déplacer", a.Guidance);
    }

    [Theory]
    [InlineData("NVMe")]
    [InlineData("SSD")]
    [InlineData("HDD")]
    [InlineData("unknown")]
    public void Never_promises_fps(string raw)
    {
        var a = GameDriveMediaAdvisor.Assess(raw);
        Assert.False(FpsClaimDetector.ContainsClaim(a.Guidance), a.Guidance);
        Assert.False(string.IsNullOrWhiteSpace(a.Guidance));
    }

    [Fact]
    public void Reports_the_media_class()
        => Assert.Equal(DriveMediaClass.Nvme, GameDriveMediaAdvisor.Assess("NVMe").Media);
}
