namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict global de capacité matérielle (synthèse des axes).</summary>
public enum HardwareCapacityVerdict
{
    /// <summary>Tous les axes évalués sont confortables pour l'usage visé.</summary>
    Ready,
    /// <summary>Convenable, avec un axe moins margé que les autres.</summary>
    Usable,
    /// <summary>Juste : un axe au moins mérite attention en priorité.</summary>
    Marginal,
    /// <summary>Aucun axe n'a pu être situé.</summary>
    Undetermined
}

/// <summary>Synthèse de la capacité matérielle sur trois axes + maillon faible.</summary>
public sealed record HardwareCapacitySummary(
    HardwareCapacityVerdict Overall,
    MemoryCapacityVerdict Memory,
    CpuCoreAdequacy Cpu,
    VramCapacityVerdict Vram,
    string WeakestLink,
    string Summary);

/// <summary>
/// Synthétise PUREMENT les trois conseils de capacité (mémoire, cœurs CPU, VRAM) en un verdict global par
/// « maillon faible » (section E). Ne refait aucun calcul : compose les verdicts déjà produits par
/// <see cref="MemoryCapacityAdvisor"/>, <see cref="CpuCoreAdvisor"/> et <see cref="VramCapacityAdvisor"/>.
///
/// <para><b>Honnêteté (fiche 00) :</b> le verdict global est celui de l'axe le PLUS JUSTE (on ne compense
/// pas une mémoire juste par un bon CPU) ; un axe non situé est signalé plutôt que supposé bon, et si
/// aucun axe n'est connu le verdict est « indéterminé » ; purement informatif (l'application ne change pas
/// le matériel) ; aucun gain de FPS annoncé.</para>
/// </summary>
public static class HardwareCapacityReport
{
    public static HardwareCapacitySummary Evaluate(
        MemoryCapacityAssessment memory, CpuCoreAssessment cpu, VramCapacityAssessment vram)
    {
        ArgumentNullException.ThrowIfNull(memory);
        ArgumentNullException.ThrowIfNull(cpu);
        ArgumentNullException.ThrowIfNull(vram);

        var axes = new (string Label, int? Rank)[]
        {
            ("mémoire", MemRank(memory.Verdict)),
            ("processeur (cœurs)", CpuRank(cpu.Adequacy)),
            ("VRAM", VramRank(vram.Verdict))
        };

        var known = axes.Where(a => a.Rank.HasValue).ToArray();
        var unknown = axes.Where(a => !a.Rank.HasValue).Select(a => a.Label).ToArray();

        if (known.Length == 0)
            return new HardwareCapacitySummary(HardwareCapacityVerdict.Undetermined,
                memory.Verdict, cpu.Adequacy, vram.Verdict, string.Empty,
                "Capacité matérielle non évaluable : aucun des axes (mémoire, cœurs CPU, VRAM) n'a pu être situé.");

        int worst = known.Max(a => a.Rank!.Value);
        var overall = worst switch
        {
            0 => HardwareCapacityVerdict.Ready,
            1 => HardwareCapacityVerdict.Usable,
            _ => HardwareCapacityVerdict.Marginal
        };

        var weakestLink = worst == 0
            ? string.Empty
            : string.Join(" et ", known.Where(a => a.Rank!.Value == worst).Select(a => a.Label));

        var unknownNote = unknown.Length > 0
            ? $" (non évalué : {string.Join(", ", unknown)})"
            : string.Empty;

        var summary = overall switch
        {
            HardwareCapacityVerdict.Ready =>
                "Matériel confortable pour l'usage visé sur les axes évalués (mémoire, cœurs CPU, VRAM)." + unknownNote,
            HardwareCapacityVerdict.Usable =>
                $"Matériel convenable pour l'usage visé ; axe le moins margé : {weakestLink}." + unknownNote,
            _ =>
                $"Matériel juste pour l'usage visé ; à regarder en priorité : {weakestLink}. " +
                "Rien ici n'est un gain de FPS garanti." + unknownNote
        };

        return new HardwareCapacitySummary(overall, memory.Verdict, cpu.Adequacy, vram.Verdict, weakestLink, summary);
    }

    // Rang commun : 0 = confortable/large, 1 = convenable, 2 = juste ; null = non situé.
    private static int? MemRank(MemoryCapacityVerdict v) => v switch
    {
        MemoryCapacityVerdict.Ample or MemoryCapacityVerdict.Comfortable => 0,
        MemoryCapacityVerdict.Adequate => 1,
        MemoryCapacityVerdict.Tight => 2,
        _ => null // Unknown
    };

    private static int? CpuRank(CpuCoreAdequacy v) => v switch
    {
        CpuCoreAdequacy.Ample or CpuCoreAdequacy.Comfortable => 0,
        CpuCoreAdequacy.Adequate => 1,
        CpuCoreAdequacy.Tight => 2,
        _ => null // Unknown
    };

    private static int? VramRank(VramCapacityVerdict v) => v switch
    {
        VramCapacityVerdict.Ample or VramCapacityVerdict.Comfortable => 0,
        VramCapacityVerdict.Adequate => 1,
        VramCapacityVerdict.Tight => 2,
        _ => null // Unknown
    };
}
