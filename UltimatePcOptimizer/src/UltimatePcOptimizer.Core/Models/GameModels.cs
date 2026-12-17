namespace UltimatePcOptimizer.Core.Models;

/// <summary>A game title the optimizer knows about, with hints used to detect it (fiche 63).</summary>
public sealed record KnownGame(
    string Id,
    string DisplayName,
    IReadOnlyList<string> NameHints,
    IReadOnlyList<string> ExeHints);

/// <summary>
/// A game detected as installed (spec fiche 63). Read-only identification; the app
/// never modifies game files or anti-cheat components (fiche 68).
/// </summary>
public sealed record GameInfo(
    string Id,
    string Name,
    string? InstallPath,
    string DetectedVia,
    string? ExecutablePath = null);
