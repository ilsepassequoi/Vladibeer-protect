using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class KnownEventInterpreterTests
{
    [Fact]
    public void Disk_io_error_is_worth_investigating()
    {
        var i = KnownEventInterpreter.Interpret("disk", 51);
        Assert.True(i.Recognized);
        Assert.Equal(EventRelevance.WorthInvestigating, i.Relevance);
        Assert.Contains("SMART", i.Note, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Kernel_power_41_matches_both_source_spellings()
    {
        foreach (var src in new[] { "Microsoft-Windows-Kernel-Power", "Kernel-Power" })
        {
            var i = KnownEventInterpreter.Interpret(src, 41);
            Assert.True(i.Recognized);
            Assert.Equal(EventRelevance.WorthInvestigating, i.Relevance);
        }
    }

    [Fact]
    public void Dcom_10016_is_flagged_as_known_noise()
    {
        var i = KnownEventInterpreter.Interpret("Microsoft-Windows-DistributedCOM", 10016);
        Assert.True(i.Recognized);
        Assert.Equal(EventRelevance.KnownNoise, i.Relevance);
    }

    [Fact]
    public void Application_crash_is_informational()
    {
        var i = KnownEventInterpreter.Interpret("Application Error", 1000);
        Assert.Equal(EventRelevance.Informational, i.Relevance);
    }

    [Fact]
    public void Whea_hardware_error_covers_every_listed_id()
    {
        foreach (var id in new[] { 1, 17, 18, 19 })
        {
            var i = KnownEventInterpreter.Interpret("Microsoft-Windows-WHEA-Logger", id);
            Assert.True(i.Recognized);
            Assert.Equal(EventRelevance.WorthInvestigating, i.Relevance);
        }
    }

    [Fact]
    public void Source_match_is_case_insensitive()
    {
        var i = KnownEventInterpreter.Interpret("DISK", 7);
        Assert.True(i.Recognized);
    }

    [Fact]
    public void Known_source_with_unlisted_id_is_not_recognized()
    {
        var i = KnownEventInterpreter.Interpret("disk", 999);
        Assert.False(i.Recognized);
        Assert.Equal(EventRelevance.Unknown, i.Relevance);
    }

    [Fact]
    public void Unknown_source_is_honestly_unknown_not_guessed()
    {
        var i = KnownEventInterpreter.Interpret("Some-Vendor-Provider", 4242);
        Assert.False(i.Recognized);
        Assert.Equal(EventRelevance.Unknown, i.Relevance);
        Assert.Contains("non répertorié", i.Note, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Partial_source_substring_does_not_falsely_match()
    {
        // "diskdiagnostic" ne doit pas être pris pour "disk".
        var i = KnownEventInterpreter.Interpret("Microsoft-Windows-DiskDiagnostic", 51);
        Assert.False(i.Recognized);
    }

    [Fact]
    public void Group_overload_uses_source_and_id()
    {
        var group = new EventLogIssueGroup(
            "disk", 51, SystemLogLevel.Error, 4,
            DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, "I/O error");
        var i = KnownEventInterpreter.Interpret(group);
        Assert.True(i.Recognized);
        Assert.Equal(EventRelevance.WorthInvestigating, i.Relevance);
    }

    [Theory]
    [InlineData("disk", 51)]
    [InlineData("Microsoft-Windows-Kernel-Power", 41)]
    [InlineData("Application Error", 1000)]
    [InlineData("Microsoft-Windows-DistributedCOM", 10016)]
    [InlineData("Some-Vendor-Provider", 4242)]
    public void Never_promises_fps(string source, int id)
    {
        var i = KnownEventInterpreter.Interpret(source, id);
        Assert.False(FpsClaimDetector.ContainsClaim(i.Note), i.Note);
        Assert.False(string.IsNullOrWhiteSpace(i.Note));
    }

    [Fact]
    public void Null_source_throws()
        => Assert.Throws<ArgumentNullException>(() => KnownEventInterpreter.Interpret(null!, 1));
}
