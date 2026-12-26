namespace UltimatePcOptimizer.Core.Preferences;

/// <summary>
/// Remembers user choices across sessions (spec fiches 04/12): which recommendations
/// the user has excluded from the plan. Excluding a recommendation must NOT hide the
/// underlying finding (fiche 12) — only the proposed action is set aside.
/// </summary>
public interface IPreferenceStore
{
    Task<IReadOnlyCollection<string>> GetExcludedRuleIdsAsync(CancellationToken ct = default);
    Task SetExcludedAsync(string ruleId, bool excluded, CancellationToken ct = default);

    /// <summary>Re-enables every excluded recommendation (clears the whole list).</summary>
    Task ClearAllExclusionsAsync(CancellationToken ct = default);
}
