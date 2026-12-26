using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class PresentMonByApplicationTests
{
    [Fact]
    public void Groups_frametimes_by_application()
    {
        var csv =
            "Application,Dropped,msBetweenPresents\n" +
            "game.exe,0,16.6\n" +
            "overlay.exe,0,8.0\n" +
            "game.exe,0,16.7\n" +
            "game.exe,0,17.0\n";

        var multi = PresentMonCsvParser.ParseByApplication(csv);

        Assert.True(multi.FrametimeColumnFound);
        Assert.True(multi.ApplicationColumnFound);
        Assert.Equal(2, multi.ByApplication.Count);
        Assert.Equal(new[] { 16.6, 16.7, 17.0 }, multi.ByApplication["game.exe"].FrametimesMs);
        Assert.Equal(new[] { 8.0 }, multi.ByApplication["overlay.exe"].FrametimesMs);
    }

    [Fact]
    public void Primary_is_the_application_with_most_frames()
    {
        var csv =
            "Application,msBetweenPresents\n" +
            "overlay.exe,8.0\n" +
            "game.exe,16.6\n" +
            "game.exe,16.7\n" +
            "game.exe,17.0\n";

        var multi = PresentMonCsvParser.ParseByApplication(csv);

        Assert.Equal("game.exe", multi.PrimaryApplication);
        Assert.NotNull(multi.Primary);
        Assert.Equal(3, multi.Primary!.FrametimesMs.Count);
    }

    [Fact]
    public void Counts_dropped_frames_per_application()
    {
        var csv =
            "Application,Dropped,msBetweenPresents\n" +
            "game.exe,1,16.6\n" +
            "game.exe,0,16.7\n" +
            "overlay.exe,1,8.0\n";

        var multi = PresentMonCsvParser.ParseByApplication(csv);

        Assert.Equal(1, multi.ByApplication["game.exe"].DroppedFrames);
        Assert.Equal(1, multi.ByApplication["overlay.exe"].DroppedFrames);
    }

    [Fact]
    public void Missing_application_column_reported_and_empty()
    {
        var csv = "msBetweenPresents\n16.6\n16.7\n";
        var multi = PresentMonCsvParser.ParseByApplication(csv);

        Assert.True(multi.FrametimeColumnFound);
        Assert.False(multi.ApplicationColumnFound);
        Assert.Empty(multi.ByApplication);
        Assert.Null(multi.Primary);
    }

    [Fact]
    public void Missing_frametime_column_reported_and_empty()
    {
        var csv = "Application,ProcessID\ngame.exe,1234\n";
        var multi = PresentMonCsvParser.ParseByApplication(csv);

        Assert.False(multi.FrametimeColumnFound);
        Assert.Empty(multi.ByApplication);
    }

    [Fact]
    public void Counts_malformed_rows_globally()
    {
        var csv =
            "Application,msBetweenPresents\n" +
            "game.exe,16.6\n" +
            "game.exe,PASUNNOMBRE\n" +
            "trop,de,colonnes,ici\n";   // msBetweenPresents (col 1) = "de" → non numérique

        var multi = PresentMonCsvParser.ParseByApplication(csv);

        Assert.Equal(2, multi.MalformedRows);
        Assert.Single(multi.ByApplication["game.exe"].FrametimesMs);
    }

    [Fact]
    public void Rows_without_application_name_are_not_attached()
    {
        var csv =
            "Application,msBetweenPresents\n" +
            "game.exe,16.6\n" +
            ",16.7\n";   // pas de nom d'application

        var multi = PresentMonCsvParser.ParseByApplication(csv);

        Assert.Single(multi.ByApplication);
        Assert.Equal(new[] { 16.6 }, multi.ByApplication["game.exe"].FrametimesMs);
    }

    [Fact]
    public void Null_input_throws()
        => Assert.Throws<ArgumentNullException>(() => PresentMonCsvParser.ParseByApplication(null!));
}
