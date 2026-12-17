using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Abstractions;

/// <summary>Result of attempting one change (spec fiche 14 error classes).</summary>
public enum ChangeOutcome { Applied, AlreadyAtDesiredValue, SkippedPreconditionFailed, PermissionDenied, NotSupported, Failed }

public sealed record ChangeResult(
    string RuleId,
    ChangeOutcome Outcome,
    string Message,
    string? BackupToken /* reference into the backup store for later restore */);

/// <summary>
/// Applies an approved, reversible change — and only ever a typed, validated one
/// (spec fiche 09/10: never a shell built from text, each privileged request typed
/// and journalised). The executor is responsible for snapshotting the prior value
/// into the backup store BEFORE applying, so every change can be rolled back
/// (fiche 99/101). The privileged variant lives in the Windows elevated component.
/// </summary>
public interface IChangeExecutor
{
    Task<ChangeResult> ApplyAsync(Recommendation recommendation, CancellationToken ct = default);
}
