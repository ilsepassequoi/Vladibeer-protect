using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class EventLogAnalyzerTests
{
    private static SystemLogEntry Entry(SystemLogLevel level, string source, int id, int minute, string msg = "m") =>
        new(level, source, id, new DateTimeOffset(2026, 1, 1, 0, minute, 0, TimeSpan.Zero), msg);

    [Fact]
    public void Empty_input_is_all_zero()
    {
        var s = EventLogAnalyzer.Analyze(Array.Empty<SystemLogEntry>());
        Assert.Equal(0, s.TotalEntries);
        Assert.Equal(0, s.InformationCount);
        Assert.Equal(0, s.WarningCount);
        Assert.Equal(0, s.ErrorCount);
        Assert.Equal(0, s.CriticalCount);
        Assert.Empty(s.TopIssues);
        Assert.False(s.HasCritical);
    }

    [Fact]
    public void Counts_each_level()
    {
        var s = EventLogAnalyzer.Analyze(new[]
        {
            Entry(SystemLogLevel.Information, "a", 1, 0),
            Entry(SystemLogLevel.Information, "a", 1, 1),
            Entry(SystemLogLevel.Warning, "b", 2, 2),
            Entry(SystemLogLevel.Error, "c", 3, 3),
            Entry(SystemLogLevel.Critical, "d", 4, 4),
        });
        Assert.Equal(5, s.TotalEntries);
        Assert.Equal(2, s.InformationCount);
        Assert.Equal(1, s.WarningCount);
        Assert.Equal(1, s.ErrorCount);
        Assert.Equal(1, s.CriticalCount);
        Assert.True(s.HasCritical);
    }

    [Fact]
    public void Information_is_counted_but_never_an_issue()
    {
        var s = EventLogAnalyzer.Analyze(new[]
        {
            Entry(SystemLogLevel.Information, "noisy", 1, 0),
            Entry(SystemLogLevel.Information, "noisy", 1, 1),
        });
        Assert.Equal(2, s.InformationCount);
        Assert.Empty(s.TopIssues);
    }

    [Fact]
    public void Recurring_source_and_event_collapse_into_one_group()
    {
        var s = EventLogAnalyzer.Analyze(new[]
        {
            Entry(SystemLogLevel.Error, "disk", 7, 1),
            Entry(SystemLogLevel.Error, "disk", 7, 5),
            Entry(SystemLogLevel.Error, "disk", 7, 3),
        });
        var g = Assert.Single(s.TopIssues);
        Assert.Equal("disk", g.Source);
        Assert.Equal(7, g.EventId);
        Assert.Equal(3, g.Count);
        Assert.Equal(1, g.FirstSeen.Minute);
        Assert.Equal(5, g.LastSeen.Minute);
    }

    [Fact]
    public void Same_source_different_event_are_separate_groups()
    {
        var s = EventLogAnalyzer.Analyze(new[]
        {
            Entry(SystemLogLevel.Error, "disk", 7, 1),
            Entry(SystemLogLevel.Error, "disk", 11, 2),
        });
        Assert.Equal(2, s.TopIssues.Count);
    }

    [Fact]
    public void Critical_outranks_more_frequent_error()
    {
        var s = EventLogAnalyzer.Analyze(new[]
        {
            Entry(SystemLogLevel.Error, "app", 1, 0),
            Entry(SystemLogLevel.Error, "app", 1, 1),
            Entry(SystemLogLevel.Error, "app", 1, 2),
            Entry(SystemLogLevel.Critical, "kernel", 9, 3),
        });
        Assert.Equal(SystemLogLevel.Critical, s.TopIssues[0].Level);
        Assert.Equal("kernel", s.TopIssues[0].Source);
    }

    [Fact]
    public void Within_same_level_higher_count_ranks_first()
    {
        var s = EventLogAnalyzer.Analyze(new[]
        {
            Entry(SystemLogLevel.Error, "rare", 1, 0),
            Entry(SystemLogLevel.Error, "common", 2, 1),
            Entry(SystemLogLevel.Error, "common", 2, 2),
        });
        Assert.Equal("common", s.TopIssues[0].Source);
        Assert.Equal(2, s.TopIssues[0].Count);
    }

    [Fact]
    public void TopIssues_cap_is_honored()
    {
        var entries = Enumerable.Range(1, 5)
            .Select(i => Entry(SystemLogLevel.Error, "src" + i, i, i))
            .ToArray();
        var s = EventLogAnalyzer.Analyze(entries, topIssues: 2);
        Assert.Equal(2, s.TopIssues.Count);
    }

    [Fact]
    public void Group_level_is_highest_seen_and_sample_reflects_it()
    {
        var s = EventLogAnalyzer.Analyze(new[]
        {
            Entry(SystemLogLevel.Warning, "svc", 4, 1, "just a warning"),
            Entry(SystemLogLevel.Error, "svc", 4, 2, "the error"),
        });
        var g = Assert.Single(s.TopIssues);
        Assert.Equal(SystemLogLevel.Error, g.Level);
        Assert.Equal("the error", g.SampleMessage);
    }

    [Fact]
    public void MinLevel_error_excludes_warnings_from_issues_but_still_counts_them()
    {
        var s = EventLogAnalyzer.Analyze(
            new[]
            {
                Entry(SystemLogLevel.Warning, "w", 1, 0),
                Entry(SystemLogLevel.Error, "e", 2, 1),
            },
            minIssueLevel: SystemLogLevel.Error);
        Assert.Equal(1, s.WarningCount);
        var g = Assert.Single(s.TopIssues);
        Assert.Equal("e", g.Source);
    }

    [Fact]
    public void Null_entries_throws()
    {
        Assert.Throws<ArgumentNullException>(() => EventLogAnalyzer.Analyze(null!));
    }

    [Fact]
    public void TopIssues_below_one_throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            EventLogAnalyzer.Analyze(Array.Empty<SystemLogEntry>(), topIssues: 0));
    }
}
