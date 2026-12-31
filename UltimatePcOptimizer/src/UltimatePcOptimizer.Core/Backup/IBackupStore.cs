namespace UltimatePcOptimizer.Core.Backup;

/// <summary>One captured prior state, enough to restore a single change (fiche 101).</summary>
public sealed record BackupEntry(
    string BackupKey,
    string RuleId,
    string? PriorValue,     // null = value did not exist before (restore = delete)
    string AppliedValue,
    DateTimeOffset CapturedAt,
    Guid SessionId);

/// <summary>
/// Persists the value that existed before a change so it can be restored later
/// (spec fiche 99 sauvegarde avant changement, fiche 101 restauration sélective).
/// A change must be recorded here BEFORE it is applied.
/// </summary>
public interface IBackupStore
{
    Task<string> CaptureAsync(BackupEntry entry, CancellationToken ct = default);
    Task<BackupEntry?> GetAsync(string backupToken, CancellationToken ct = default);
    Task<IReadOnlyList<BackupEntry>> ListAsync(CancellationToken ct = default);
    Task RemoveAsync(string backupToken, CancellationToken ct = default);
}
