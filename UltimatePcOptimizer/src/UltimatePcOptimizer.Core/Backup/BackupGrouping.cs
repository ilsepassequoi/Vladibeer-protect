namespace UltimatePcOptimizer.Core.Backup;

/// <summary>
/// Pure selection helpers over backup entries, for selective and grouped restore
/// (spec fiches 101/69). No I/O — operates on entries a store returned.
/// </summary>
public static class BackupGrouping
{
    /// <summary>Entries whose rule id starts with the given prefix (e.g. a game's profile rules).</summary>
    public static IReadOnlyList<BackupEntry> ByRulePrefix(IEnumerable<BackupEntry> entries, string rulePrefix) =>
        entries.Where(e => e.RuleId.StartsWith(rulePrefix, StringComparison.Ordinal)).ToList();

    /// <summary>Entries captured in one session, newest first (to restore a whole run).</summary>
    public static IReadOnlyList<BackupEntry> ForSession(IEnumerable<BackupEntry> entries, Guid sessionId) =>
        entries.Where(e => e.SessionId == sessionId)
               .OrderByDescending(e => e.CapturedAt)
               .ToList();

    /// <summary>Groups entries by rule id, most recent capture first within each group.</summary>
    public static IReadOnlyList<IGrouping<string, BackupEntry>> ByRule(IEnumerable<BackupEntry> entries) =>
        entries.OrderByDescending(e => e.CapturedAt)
               .GroupBy(e => e.RuleId)
               .ToList();
}
