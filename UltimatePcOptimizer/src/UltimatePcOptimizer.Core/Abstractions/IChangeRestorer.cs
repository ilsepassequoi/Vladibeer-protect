namespace UltimatePcOptimizer.Core.Abstractions;

/// <summary>
/// Restores a previously captured value by its backup token (spec fiche 101,
/// restauration sélective). Implemented by the Windows change executor; behind an
/// interface so the UI depends on Core, not on the Windows implementation.
/// </summary>
public interface IChangeRestorer
{
    Task<ChangeResult> RestoreAsync(string backupToken, CancellationToken ct = default);
}
