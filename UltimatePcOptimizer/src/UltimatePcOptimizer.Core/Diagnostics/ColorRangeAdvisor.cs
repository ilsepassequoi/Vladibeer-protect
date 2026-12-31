namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Plage de couleurs du signal de sortie.</summary>
public enum ColorOutputRange
{
    /// <summary>Complète (0-255) : attendue pour un écran PC.</summary>
    Full,
    /// <summary>Limitée (16-235) : signal vidéo ; délave les noirs sur un écran PC.</summary>
    Limited,
    /// <summary>Indisponible.</summary>
    Unknown
}

/// <summary>Verdict sur la plage de couleurs.</summary>
public enum ColorRangeVerdict
{
    /// <summary>Plage complète : correcte pour un écran PC.</summary>
    FullCorrect,
    /// <summary>Plage limitée sur un écran PC : à corriger (couleurs délavées).</summary>
    LimitedOnMonitor,
    /// <summary>Plage limitée sur un téléviseur : souvent attendu, à vérifier.</summary>
    LimitedOnTelevision,
    /// <summary>Indéterminé.</summary>
    Unknown
}

/// <summary>Bilan de la plage de couleurs + conseil guidé.</summary>
public sealed record ColorRangeAdvice(
    ColorRangeVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la plage de couleurs de SORTIE (RGB complet 0-255 vs limité 16-235), un problème
/// fréquent en HDMI où le GPU passe par défaut en plage LIMITÉE et délave les noirs sur un écran PC (spec
/// fiche 23 / écrans).
///
/// <para><b>Honnêteté (fiche 00) :</b> il s'agit de JUSTESSE DES COULEURS (noirs, contraste), PAS de
/// performance — aucun gain de FPS n'est promis, c'est dit explicitement. Le conseil est GUIDÉ (panneau
/// NVIDIA/AMD) et réversible ; l'application ne modifie rien. Sur un TÉLÉVISEUR, la plage limitée est
/// souvent le réglage attendu : l'avis le reconnaît plutôt que d'imposer « Complet » à l'aveugle. Plage
/// inconnue → inconnu.</para>
/// </summary>
public static class ColorRangeAdvisor
{
    public static ColorRangeAdvice Assess(ColorOutputRange currentRange, bool displayIsTelevision)
    {
        switch (currentRange)
        {
            case ColorOutputRange.Full:
                return new ColorRangeAdvice(ColorRangeVerdict.FullCorrect, false,
                    "Plage de couleurs complète (0-255) : c'est le réglage correct pour un écran PC. Rien à faire.");

            case ColorOutputRange.Limited when displayIsTelevision:
                return new ColorRangeAdvice(ColorRangeVerdict.LimitedOnTelevision, false,
                    "Plage limitée (16-235) sur un téléviseur : c'est souvent le réglage ATTENDU (les TV s'attendent " +
                    "au signal vidéo limité). Vérifier qu'il correspond au réglage de la TV — certaines veulent " +
                    "« Complet » en mode PC. Concerne la justesse des couleurs, pas les FPS.");

            case ColorOutputRange.Limited:
                return new ColorRangeAdvice(ColorRangeVerdict.LimitedOnMonitor, true,
                    "Plage de couleurs limitée (16-235) sur un écran PC — typique en HDMI : noirs délavés et " +
                    "contraste réduit. Régler la plage de sortie sur « Complet » (0-255) dans le panneau " +
                    "NVIDIA/AMD. Guidé et réversible ; cela concerne la justesse des couleurs, pas les FPS.");

            default:
                return new ColorRangeAdvice(ColorRangeVerdict.Unknown, false,
                    "Plage de couleurs de sortie indisponible : impossible de juger.");
        }
    }
}
