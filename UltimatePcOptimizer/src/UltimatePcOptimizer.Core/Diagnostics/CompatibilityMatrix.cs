using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Checks whether a feature is available on the detected Windows before a rule proposes
/// it (spec fiche 15: "vérifier les API disponibles… refuser proprement une fonction
/// incompatible"). Conservative when data is missing: a check only returns false when it
/// can positively establish incompatibility, so a missing build never blocks blindly.
/// Pure and unit-tested.
/// </summary>
public static class CompatibilityMatrix
{
    /// <summary>Windows 10 2004 (19041): first build with Hardware-Accelerated GPU Scheduling.</summary>
    public const int HagsMinBuild = 19041;
    /// <summary>Windows 11 minimum build.</summary>
    public const int Windows11MinBuild = 22000;

    public static bool IsWindows11(WindowsInfo w) => MeetsMinBuild(w, Windows11MinBuild);

    /// <summary>HAGS is available unless the build is known and older than 19041.</summary>
    public static bool SupportsHags(WindowsInfo w) => MeetsMinBuild(w, HagsMinBuild);

    /// <summary>Generic minimum-build check. True when the build is unknown (never blocks blindly).</summary>
    public static bool MeetsMinBuild(WindowsInfo w, int minBuild) =>
        w?.Build is not { IsAvailable: true } || w.Build.Value >= minBuild;
}
