using System;
using System.Text;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class PresentMonCsvParserTests
{
    private const string Header =
        "Application,ProcessID,SwapChainAddress,Runtime,SyncInterval,PresentFlags,Dropped,TimeInSeconds,msBetweenPresents,msInPresentAPI,msBetweenDisplayChange";

    [Fact]
    public void Extracts_frametimes_in_order()
    {
        var csv = Header + "\n" +
            "game.exe,1234,0xABCD,DXGI,1,0,0,0.000,16.6,0.5,16.6\n" +
            "game.exe,1234,0xABCD,DXGI,1,0,0,0.016,16.7,0.5,16.7\n" +
            "game.exe,1234,0xABCD,DXGI,1,0,0,0.033,20.1,0.5,20.1\n";

        var cap = PresentMonCsvParser.Parse(csv);

        Assert.True(cap.FrametimeColumnFound);
        Assert.True(cap.IsUsable);
        Assert.Equal(new[] { 16.6, 16.7, 20.1 }, cap.FrametimesMs);
        Assert.Equal("game.exe", cap.Application);
        Assert.Equal(0, cap.MalformedRows);
    }

    [Fact]
    public void Counts_dropped_frames()
    {
        var csv = Header + "\n" +
            "game.exe,1,0xA,DXGI,1,0,0,0.0,16.6,0.5,16.6\n" +
            "game.exe,1,0xA,DXGI,1,0,1,0.0,16.6,0.5,16.6\n" +
            "game.exe,1,0xA,DXGI,1,0,1,0.0,16.6,0.5,16.6\n";

        var cap = PresentMonCsvParser.Parse(csv);

        Assert.Equal(2, cap.DroppedFrames);
        Assert.Equal(3, cap.FrametimesMs.Count);
    }

    [Theory]
    [InlineData("MsBetweenPresents")]   // casse différente
    [InlineData("FrameTime")]           // en-tête alternatif
    public void Recognizes_alternative_frametime_headers(string headerName)
    {
        var csv = $"Application,{headerName}\ngame.exe,16.6\ngame.exe,16.7\n";
        var cap = PresentMonCsvParser.Parse(csv);
        Assert.True(cap.FrametimeColumnFound);
        Assert.Equal(new[] { 16.6, 16.7 }, cap.FrametimesMs);
    }

    [Fact]
    public void Prefers_msBetweenPresents_over_displayChange()
    {
        // Les deux colonnes présentes : on doit prendre msBetweenPresents (valeurs 16.x).
        var csv = "msBetweenDisplayChange,msBetweenPresents\n99.0,16.6\n99.0,16.7\n";
        var cap = PresentMonCsvParser.Parse(csv);
        Assert.Equal(new[] { 16.6, 16.7 }, cap.FrametimesMs);
    }

    [Fact]
    public void Skips_and_counts_malformed_rows()
    {
        var csv = Header + "\n" +
            "game.exe,1,0xA,DXGI,1,0,0,0.0,16.6,0.5,16.6\n" +
            "ligne,trop,courte\n" +                                   // trop peu de colonnes
            "game.exe,1,0xA,DXGI,1,0,0,0.0,PASUNNOMBRE,0.5,16.6\n" +  // temps non numérique
            "game.exe,1,0xA,DXGI,1,0,0,0.0,17.0,0.5,17.0\n";

        var cap = PresentMonCsvParser.Parse(csv);

        Assert.Equal(new[] { 16.6, 17.0 }, cap.FrametimesMs);
        Assert.Equal(2, cap.MalformedRows);
    }

    [Fact]
    public void Ignores_non_positive_frametimes_without_counting_them_malformed()
    {
        var csv = "Application,msBetweenPresents\n" +
            "g,0\n" +      // 0 → ignoré
            "g,-5\n" +     // négatif → ignoré
            "g,16.6\n";

        var cap = PresentMonCsvParser.Parse(csv);

        Assert.Equal(new[] { 16.6 }, cap.FrametimesMs);
        Assert.Equal(0, cap.MalformedRows);
    }

    [Fact]
    public void Reports_when_no_frametime_column_present()
    {
        var csv = "Application,ProcessID,TimeInSeconds\ngame.exe,1234,0.0\n";
        var cap = PresentMonCsvParser.Parse(csv);

        Assert.False(cap.FrametimeColumnFound);
        Assert.False(cap.IsUsable);
        Assert.Empty(cap.FrametimesMs);
    }

    [Fact]
    public void Handles_crlf_line_endings()
    {
        var csv = "Application,msBetweenPresents\r\ngame.exe,16.6\r\ngame.exe,16.7\r\n";
        var cap = PresentMonCsvParser.Parse(csv);
        Assert.Equal(new[] { 16.6, 16.7 }, cap.FrametimesMs);
    }

    [Fact]
    public void Empty_input_is_not_usable()
    {
        var cap = PresentMonCsvParser.Parse("   \n  \n");
        Assert.False(cap.FrametimeColumnFound);
        Assert.Empty(cap.FrametimesMs);
    }

    [Fact]
    public void Null_input_throws()
        => Assert.Throws<ArgumentNullException>(() => PresentMonCsvParser.Parse(null!));

    [Fact]
    public void Parsed_capture_feeds_the_frametime_analyzer()
    {
        var sb = new StringBuilder("Application,msBetweenPresents\n");
        for (int i = 0; i < 1200; i++)
            sb.Append("game.exe,16.6\n");

        var cap = PresentMonCsvParser.Parse(sb.ToString());
        var stats = FrametimeAnalyzer.Analyze(cap.FrametimesMs);

        Assert.Equal(1200, stats.Count);
        Assert.True(stats.IsConclusive()); // ≥ 1000 images, variabilité stable
    }
}
