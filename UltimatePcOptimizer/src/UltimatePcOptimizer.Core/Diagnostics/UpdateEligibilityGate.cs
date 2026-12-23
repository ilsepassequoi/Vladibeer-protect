namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Architecture processeur, normalisée.</summary>
public enum CpuArch { X86, X64, Arm64, Unknown }

/// <summary>Raison pour laquelle un paquet de mise à jour ne peut pas être proposé à cette machine.</summary>
public enum UpdateEligibilityProblem
{
    /// <summary>L'architecture du paquet ne peut pas s'exécuter sur celle de la machine.</summary>
    ArchitectureIncompatible,
    /// <summary>La build de Windows est antérieure au minimum requis par le paquet.</summary>
    OsBuildTooOld,
    /// <summary>Architecture inconnue d'un côté ou de l'autre : impossible de garantir la compatibilité.</summary>
    UnknownArchitecture
}

/// <summary>Ce que le paquet de mise à jour exige. <see cref="MinimumOsBuild"/> ≤ 0 signifie « aucune exigence d'OS ».</summary>
public sealed record PackageRequirements(CpuArch Architecture, int MinimumOsBuild);

/// <summary>Faits sur la machine cible (fournis par Windows : architecture et numéro de build de l'OS).</summary>
public sealed record MachineTarget(CpuArch Architecture, int OsBuild);

/// <summary>Verdict d'éligibilité. <see cref="RunsEmulated"/> indique une exécution en émulation/compatibilité.</summary>
public sealed record UpdateEligibility(
    bool Eligible,
    bool RunsEmulated,
    IReadOnlyList<UpdateEligibilityProblem> Problems,
    string Summary);

/// <summary>
/// Décide PUREMENT si un paquet de mise à jour peut s'exécuter sur la machine, avant même de le
/// proposer (spec fiches 15/17). Un installeur ne doit jamais être offert pour une architecture que
/// la machine ne peut pas exécuter, ni pour une build de Windows trop ancienne — sinon la mise à jour
/// échoue (ou pire) après téléchargement.
///
/// <para>Règles d'architecture, conservatrices et documentées : correspondance exacte → éligible ; un
/// paquet x86 s'exécute sur x64 et ARM64 (WOW64 / émulation) ; un paquet x64 s'exécute sur ARM64
/// (émulation x64 de Windows 11 on Arm) ; tout le reste est refusé. Les faits machine (architecture,
/// build) viennent de Windows (🔲) ; ici ce sont des entrées. Honnête (fiche 00) : en cas de doute
/// (architecture inconnue), on refuse plutôt que de supposer.</para>
/// </summary>
public static class UpdateEligibilityGate
{
    public static UpdateEligibility Evaluate(MachineTarget machine, PackageRequirements required)
    {
        ArgumentNullException.ThrowIfNull(machine);
        ArgumentNullException.ThrowIfNull(required);

        var problems = new List<UpdateEligibilityProblem>();
        bool emulated = false;

        if (required.Architecture == CpuArch.Unknown || machine.Architecture == CpuArch.Unknown)
        {
            problems.Add(UpdateEligibilityProblem.UnknownArchitecture);
        }
        else
        {
            var (ok, runsEmulated) = ArchCompatible(required.Architecture, machine.Architecture);
            emulated = runsEmulated;
            if (!ok) problems.Add(UpdateEligibilityProblem.ArchitectureIncompatible);
        }

        if (required.MinimumOsBuild > 0 && machine.OsBuild < required.MinimumOsBuild)
            problems.Add(UpdateEligibilityProblem.OsBuildTooOld);

        bool eligible = problems.Count == 0;
        return new UpdateEligibility(eligible, eligible && emulated, problems,
            BuildSummary(eligible, emulated, problems, machine, required));
    }

    /// <summary>(peut s'exécuter, en émulation) pour un paquet d'architecture <paramref name="required"/> sur <paramref name="machine"/>.</summary>
    private static (bool Ok, bool Emulated) ArchCompatible(CpuArch required, CpuArch machine)
    {
        if (required == machine) return (true, false);
        return (required, machine) switch
        {
            (CpuArch.X86, CpuArch.X64) => (true, true),    // WOW64
            (CpuArch.X86, CpuArch.Arm64) => (true, true),  // émulation
            (CpuArch.X64, CpuArch.Arm64) => (true, true),  // émulation x64 (Windows 11 on Arm)
            _ => (false, false)
        };
    }

    private static string BuildSummary(
        bool eligible, bool emulated, IReadOnlyList<UpdateEligibilityProblem> problems,
        MachineTarget machine, PackageRequirements required)
    {
        if (eligible)
            return emulated
                ? $"Mise à jour éligible : paquet {required.Architecture} exécuté en émulation sur {machine.Architecture}."
                : "Mise à jour éligible pour cette machine.";

        var parts = new List<string>();
        if (problems.Contains(UpdateEligibilityProblem.UnknownArchitecture))
            parts.Add("architecture indéterminée (compatibilité non garantie)");
        if (problems.Contains(UpdateEligibilityProblem.ArchitectureIncompatible))
            parts.Add($"architecture incompatible (paquet {required.Architecture}, machine {machine.Architecture})");
        if (problems.Contains(UpdateEligibilityProblem.OsBuildTooOld))
            parts.Add($"build Windows trop ancienne (requis ≥ {required.MinimumOsBuild}, machine {machine.OsBuild})");

        return "Mise à jour non proposée : " + string.Join(" ; ", parts) + ".";
    }
}

/// <summary>Normalise une chaîne d'architecture renvoyée par le système en <see cref="CpuArch"/>.</summary>
public static class CpuArchParser
{
    public static CpuArch Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return CpuArch.Unknown;
        return value.Trim().ToLowerInvariant() switch
        {
            "x64" or "amd64" or "x86_64" or "x86-64" or "em64t" => CpuArch.X64,
            "arm64" or "aarch64" => CpuArch.Arm64,
            "x86" or "i386" or "i486" or "i586" or "i686" or "ia32" => CpuArch.X86,
            _ => CpuArch.Unknown
        };
    }
}
