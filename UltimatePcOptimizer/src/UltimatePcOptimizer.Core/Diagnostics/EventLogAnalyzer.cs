namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Severity of a system log entry. Values ascend with severity so that comparisons and
/// descending sorts put the most serious first. Mirrors the Windows Event Log levels that
/// matter for a health report (Verbose is intentionally left out).
/// </summary>
public enum SystemLogLevel
{
    Information = 0,
    Warning = 1,
    Error = 2,
    Critical = 3
}

/// <summary>
/// One platform-neutral system log entry. The Windows side (reading the Event Log) fills these
/// in; the analyzer never reads the log itself, so it stays pure and testable.
/// </summary>
/// <param name="Level">Severity.</param>
/// <param name="Source">The provider/source name, e.g. "disk" or "Application Error".</param>
/// <param name="EventId">The numeric event id.</param>
/// <param name="Timestamp">When the entry was recorded.</param>
/// <param name="Message">The entry's message (already redacted of secrets upstream).</param>
public sealed record SystemLogEntry(
    SystemLogLevel Level,
    string Source,
    int EventId,
    DateTimeOffset Timestamp,
    string Message);

/// <summary>
/// Pure analyzer for system log entries (spec fiche 27 — journaux système / erreurs). It does
/// NOT read the Windows Event Log — that platform step is marked 🔲 and lives on the Windows
/// side. Given entries it has been handed, it:
/// <list type="bullet">
///   <item>counts entries by level;</item>
///   <item>collapses repeated problems (same source + event id) into ranked groups with a
///   count and a first/last-seen window;</item>
///   <item>ranks issues by severity, then frequency, then recency, deterministically.</item>
/// </list>
///
/// <para>Honesty (fiche 00): this summarizes what Windows already reported. It does not
/// diagnose a root cause, assert a fix, or change anything — a surfaced event is information
/// for the user, and any follow-up stays guided. Noisy Information-level entries are counted
/// but never presented as issues.</para>
/// </summary>
public static class EventLogAnalyzer
{
    /// <summary>Default cap on the number of issue groups surfaced, to keep the report bounded.</summary>
    public const int DefaultTopIssues = 10;

    /// <summary>
    /// Summarizes <paramref name="entries"/>.
    /// </summary>
    /// <param name="entries">The entries to analyze. Must not be null (individual items must not be null).</param>
    /// <param name="minIssueLevel">Lowest level counted as an "issue" and grouped. Defaults to
    /// <see cref="SystemLogLevel.Warning"/>. Entries below it are still counted, never grouped.</param>
    /// <param name="topIssues">Maximum number of issue groups to surface. Must be &gt;= 1. Defaults to <see cref="DefaultTopIssues"/>.</param>
    public static EventLogSummary Analyze(
        IEnumerable<SystemLogEntry> entries,
        SystemLogLevel minIssueLevel = SystemLogLevel.Warning,
        int topIssues = DefaultTopIssues)
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (topIssues < 1)
            throw new ArgumentOutOfRangeException(nameof(topIssues), "Le nombre d'entrées à remonter doit être au moins 1.");

        var list = entries.ToList();
        if (list.Any(e => e is null))
            throw new ArgumentException("Les entrées de journal ne peuvent pas être nulles.", nameof(entries));

        int info = 0, warn = 0, err = 0, crit = 0;
        foreach (var e in list)
        {
            switch (e.Level)
            {
                case SystemLogLevel.Information: info++; break;
                case SystemLogLevel.Warning: warn++; break;
                case SystemLogLevel.Error: err++; break;
                case SystemLogLevel.Critical: crit++; break;
            }
        }

        var groups = list
            .Where(e => e.Level >= minIssueLevel)
            .GroupBy(e => (e.Source, e.EventId))
            .Select(g =>
            {
                var sample = g
                    .OrderByDescending(e => e.Level)
                    .ThenByDescending(e => e.Timestamp)
                    .First();
                return new EventLogIssueGroup(
                    Source: g.Key.Source,
                    EventId: g.Key.EventId,
                    Level: g.Max(e => e.Level),
                    Count: g.Count(),
                    FirstSeen: g.Min(e => e.Timestamp),
                    LastSeen: g.Max(e => e.Timestamp),
                    SampleMessage: sample.Message);
            })
            // Most severe first, then most frequent, then most recent; final tiebreak keeps it deterministic.
            .OrderByDescending(x => x.Level)
            .ThenByDescending(x => x.Count)
            .ThenByDescending(x => x.LastSeen)
            .ThenBy(x => x.Source, StringComparer.Ordinal)
            .ThenBy(x => x.EventId)
            .Take(topIssues)
            .ToList();

        return new EventLogSummary(
            InformationCount: info,
            WarningCount: warn,
            ErrorCount: err,
            CriticalCount: crit,
            TotalEntries: list.Count,
            TopIssues: groups);
    }
}

/// <summary>A recurring problem collapsed from entries sharing a source and event id.</summary>
/// <param name="Source">The provider/source name.</param>
/// <param name="EventId">The numeric event id.</param>
/// <param name="Level">The highest severity seen in the group.</param>
/// <param name="Count">How many entries fell into the group.</param>
/// <param name="FirstSeen">Earliest timestamp in the group.</param>
/// <param name="LastSeen">Latest timestamp in the group.</param>
/// <param name="SampleMessage">A representative message (highest level, then most recent).</param>
public sealed record EventLogIssueGroup(
    string Source,
    int EventId,
    SystemLogLevel Level,
    int Count,
    DateTimeOffset FirstSeen,
    DateTimeOffset LastSeen,
    string SampleMessage);

/// <summary>Result of <see cref="EventLogAnalyzer.Analyze"/>.</summary>
/// <param name="InformationCount">Information-level entries seen.</param>
/// <param name="WarningCount">Warning-level entries seen.</param>
/// <param name="ErrorCount">Error-level entries seen.</param>
/// <param name="CriticalCount">Critical-level entries seen.</param>
/// <param name="TotalEntries">Total entries analyzed.</param>
/// <param name="TopIssues">Ranked, bounded list of recurring issues.</param>
public sealed record EventLogSummary(
    int InformationCount,
    int WarningCount,
    int ErrorCount,
    int CriticalCount,
    int TotalEntries,
    IReadOnlyList<EventLogIssueGroup> TopIssues)
{
    /// <summary>True when at least one Critical entry was seen.</summary>
    public bool HasCritical => CriticalCount > 0;
}
