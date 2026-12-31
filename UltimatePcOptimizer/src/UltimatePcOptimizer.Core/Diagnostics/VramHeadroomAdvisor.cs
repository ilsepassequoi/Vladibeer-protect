namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Marge de mémoire vidéo (VRAM) disponible.</summary>
public enum VramVerdict
{
    /// <summary>Marge confortable.</summary>
    Comfortable,

    /// <summary>Marge faible : à surveiller.</summary>
    Tight,

    /// <summary>VRAM saturée : textures/résolution à baisser.</summary>
    Over
}

/// <summary>Résultat de <see cref="VramHeadroomAdvisor.Advise"/>.</summary>
/// <param name="Verdict">Confortable / Faible / Saturée.</param>
/// <param name="UsedGib">VRAM utilisée (Gio).</param>
/// <param name="TotalGib">VRAM totale (Gio).</param>
/// <param name="FreeGib">VRAM libre (Gio).</param>
/// <param name="UsedPercent">Pourcentage de VRAM utilisée.</param>
/// <param name="Advice">Explication honnête, guidée.</param>
public sealed record VramHeadroomAdvice(
    VramVerdict Verdict,
    double UsedGib,
    double TotalGib,
    double FreeGib,
    double UsedPercent,
    string Advice);

/// <summary>
/// Évalue la marge de mémoire vidéo (section F, thème GPU). Honnête et sans placebo : une VRAM
/// presque pleine ne coûte pas « un nombre de FPS » fixe, mais lorsqu'un jeu dépasse la VRAM
/// disponible, le pilote doit faire transiter les textures par la RAM système — d'où du
/// <b>pop-in de textures</b> et des <b>micro-saccades de streaming</b>. Le levier honnête est de
/// baisser d'un cran la qualité des textures ou la résolution, pas un « tweak magique ».
///
/// <para>Logique pure et déterministe : elle raisonne sur des Gio utilisés/total lus ailleurs
/// (le total vient de l'inventaire matériel <c>HardwareInventory.VideoMemoryBytes</c>, l'usage côté
/// Windows 🔲). Conseil <b>guidé</b> ; elle ne change aucun réglage et n'annonce jamais de gain de FPS.</para>
/// </summary>
public static class VramHeadroomAdvisor
{
    /// <summary>Au-dessus de ce pourcentage utilisé, la marge est faible.</summary>
    public const double TightUsedPercent = 85.0;

    /// <summary>Au-dessus de ce pourcentage utilisé, la VRAM est considérée saturée.</summary>
    public const double OverUsedPercent = 95.0;

    /// <summary>Évalue la marge VRAM.</summary>
    /// <param name="usedVramGib">VRAM utilisée en Gio (≥ 0, finie, ≤ <paramref name="totalVramGib"/>).</param>
    /// <param name="totalVramGib">VRAM totale en Gio (&gt; 0, finie).</param>
    public static VramHeadroomAdvice Advise(double usedVramGib, double totalVramGib)
    {
        if (totalVramGib <= 0 || double.IsNaN(totalVramGib) || double.IsInfinity(totalVramGib))
            throw new ArgumentOutOfRangeException(nameof(totalVramGib), "La VRAM totale doit être un nombre fini strictement positif.");
        if (usedVramGib < 0 || double.IsNaN(usedVramGib) || double.IsInfinity(usedVramGib))
            throw new ArgumentOutOfRangeException(nameof(usedVramGib), "La VRAM utilisée doit être un nombre fini positif ou nul.");
        if (usedVramGib > totalVramGib)
            throw new ArgumentOutOfRangeException(nameof(usedVramGib), "La VRAM utilisée ne peut pas dépasser la VRAM totale.");

        double usedPercent = usedVramGib / totalVramGib * 100.0;
        double freeGib = totalVramGib - usedVramGib;

        VramVerdict verdict =
            usedPercent >= OverUsedPercent ? VramVerdict.Over
            : usedPercent >= TightUsedPercent ? VramVerdict.Tight
            : VramVerdict.Comfortable;

        string advice = verdict switch
        {
            VramVerdict.Over =>
                $"VRAM saturée ({usedGib(usedVramGib)} / {usedGib(totalVramGib)} Gio, {usedPercent:0.#} %). " +
                "Au-delà de la VRAM disponible, les textures transitent par la RAM système : pop-in et " +
                "micro-saccades. Baissez d'un cran la qualité des textures ou la résolution. Ce n'est pas un " +
                "gain de FPS, mais cela supprime le streaming forcé des textures.",
            VramVerdict.Tight =>
                $"Marge VRAM faible ({usedGib(usedVramGib)} / {usedGib(totalVramGib)} Gio, {usedPercent:0.#} %). " +
                "Rien de bloquant, mais si vous constatez du pop-in de textures, baissez la qualité des textures " +
                "d'un cran. Aucun effet direct sur les FPS.",
            _ =>
                $"Marge VRAM confortable ({usedGib(usedVramGib)} / {usedGib(totalVramGib)} Gio, {usedPercent:0.#} %). Rien à faire."
        };

        return new VramHeadroomAdvice(verdict, usedVramGib, totalVramGib, freeGib, usedPercent, advice);

        static string usedGib(double v) => v.ToString("0.#");
    }
}
