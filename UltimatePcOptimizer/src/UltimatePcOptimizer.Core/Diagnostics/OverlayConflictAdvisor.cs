namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Risque de conflit entre overlays en jeu.</summary>
public enum OverlayConflictRisk
{
    /// <summary>Aucun overlay connu actif.</summary>
    None,
    /// <summary>Un seul overlay : risque faible.</summary>
    Low,
    /// <summary>Plusieurs injecteurs simultanés : risque accru.</summary>
    Elevated
}

/// <summary>Bilan des overlays en jeu détectés + conseil guidé.</summary>
public sealed record OverlayConflictAssessment(
    OverlayConflictRisk Risk,
    IReadOnlyList<string> RecognizedOverlays,
    string Guidance);

/// <summary>
/// Repère PUREMENT les applications connues pour POUVOIR injecter un overlay en jeu (RivaTuner, MSI
/// Afterburner, Discord, Xbox Game Bar, Overwolf, Medal, XSplit) parmi les processus en cours, et juge le
/// risque de CONFLIT (spec fiches 25/68). Plusieurs injecteurs d'overlay simultanés sont une cause
/// documentée de micro-saccades et de plantages, et peuvent attirer l'attention d'un anti-triche.
///
/// <para><b>Honnêteté (fiche 00) :</b> la reconnaissance se fait par nom de processus EXACT (jamais par
/// sous-chaîne — pas de faux positif), sur un catalogue PETIT et à haute confiance ; la présence d'un
/// processus ne prouve pas qu'un overlay est effectivement affiché, d'où « peut injecter ». L'application
/// ne désactive RIEN — conseil guidé seulement ; aucun lien avec les FPS n'est promis. Anti-triche :
/// aucune action, simple mise en garde (fiche 68).</para>
/// </summary>
public static class OverlayConflictAdvisor
{
    // Nom de processus normalisé (sans « .exe », minuscules) → nom lisible. Plusieurs variantes
    // peuvent pointer vers le même overlay (dédupliqué par nom lisible).
    private static readonly IReadOnlyDictionary<string, string> Known = new Dictionary<string, string>
    {
        ["rtss"] = "RivaTuner (RTSS)",
        ["rivatunerstatisticsserver"] = "RivaTuner (RTSS)",
        ["msiafterburner"] = "MSI Afterburner",
        ["discord"] = "Discord",
        ["overwolf"] = "Overwolf",
        ["medal"] = "Medal",
        ["xsplit"] = "XSplit",
        ["gamebar"] = "Xbox Game Bar",
        ["gamebarftserver"] = "Xbox Game Bar"
    };

    /// <summary>Vrai si le nom de processus désigne une application connue pour pouvoir injecter un overlay.</summary>
    public static bool IsKnownOverlay(string? processName) => TryResolve(processName, out _);

    private static bool TryResolve(string? processName, out string friendly)
    {
        friendly = string.Empty;
        if (string.IsNullOrWhiteSpace(processName))
            return false;

        var name = processName.Trim().ToLowerInvariant();
        if (name.EndsWith(".exe", StringComparison.Ordinal))
            name = name[..^4];

        return Known.TryGetValue(name, out friendly!);
    }

    public static OverlayConflictAssessment Assess(IEnumerable<string> runningProcessNames)
    {
        ArgumentNullException.ThrowIfNull(runningProcessNames);

        var recognized = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var proc in runningProcessNames)
            if (TryResolve(proc, out var friendly))
                recognized.Add(friendly);

        var list = recognized.ToArray();
        var risk =
            list.Length == 0 ? OverlayConflictRisk.None
            : list.Length == 1 ? OverlayConflictRisk.Low
            : OverlayConflictRisk.Elevated;

        var guidance = risk switch
        {
            OverlayConflictRisk.None =>
                "Aucune application connue pour injecter un overlay en jeu n'a été repérée parmi les processus.",
            OverlayConflictRisk.Low =>
                $"Un overlay en jeu connu est actif ({list[0]}) : usage normal, risque de conflit faible.",
            _ =>
                $"Plusieurs applications connues pour pouvoir injecter un overlay en jeu sont actives " +
                $"({string.Join(", ", list)}). Plusieurs injecteurs simultanés augmentent le risque de conflits de " +
                "hook (micro-saccades, plantages) et peuvent attirer l'attention d'un anti-triche. En cas de " +
                "saccades ou de plantages, gardez l'overlay que vous utilisez et désactivez les autres (guidé — " +
                "l'application ne désactive rien)."
        };

        return new OverlayConflictAssessment(risk, list, guidance);
    }
}
