namespace UltimatePcOptimizer.Core.Models;

/// <summary>Kind of temporary data (spec fiche 29). Only safe, well-understood categories.</summary>
public enum CleanupCategory { UserTemp, WindowsTemp }

/// <summary>A candidate temp item discovered on disk, before the safety decision.</summary>
public sealed record CleanupCandidate(
    CleanupCategory Category,
    string Description,
    long SizeBytes,
    double AgeHours,
    bool Locked);

/// <summary>A scanned item with its keep/clean decision and why (spec fiche 29).</summary>
public sealed record CleanupItem(
    CleanupCategory Category,
    string Description,
    long SizeBytes,
    bool Excluded,
    string? ExclusionReason);

/// <summary>
/// Read-only cleanup scan result (spec fiche 29). The app shows the recoverable size
/// and a preview; it does NOT delete anything in this phase — deletion is a separate,
/// confirmed step, and nothing locked, in use or recent is ever proposed.
/// </summary>
public sealed record CleanupScan(IReadOnlyList<CleanupItem> Items)
{
    public static CleanupScan Empty { get; } = new(Array.Empty<CleanupItem>());

    public long RecoverableBytes => Items.Where(i => !i.Excluded).Sum(i => i.SizeBytes);
    public long ExcludedBytes => Items.Where(i => i.Excluded).Sum(i => i.SizeBytes);
    public long TotalBytes => Items.Sum(i => i.SizeBytes);
}
