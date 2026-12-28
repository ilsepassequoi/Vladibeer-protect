namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la distance d'affichage (draw / view / LOD distance).</summary>
public enum DrawDistanceVerdict
{
    /// <summary>Compétition : garder une distance haute pour voir les ennemis lointains.</summary>
    KeepHighForVisibility,
    /// <summary>CPU goulot + au maximum : la baisser est l'un des leviers CPU les plus efficaces.</summary>
    LowerFromMaxCpuLever,
    /// <summary>CPU goulot + déjà réduite : la baisser encore aide, de façon plus modeste.</summary>
    LowerFurtherModest,
    /// <summary>Au maximum sans être CPU goulot : correct ; si GPU goulot, elle n'aide guère.</summary>
    MaxNotCpuBoundLookElsewhere,
    /// <summary>Sous le maximum sans être CPU goulot : possible de la monter pour plus de détail lointain.</summary>
    BelowMaxCanRaise
}

/// <summary>Bilan de la distance d'affichage + conseil guidé.</summary>
public sealed record DrawDistanceAdvice(
    DrawDistanceVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la DISTANCE D'AFFICHAGE (draw / view / LOD distance) d'un jeu — jusqu'où et à quel
/// niveau de détail les objets sont rendus — d'après le fait d'être limité par le CPU en voulant plus
/// d'images, d'être déjà au maximum, et d'avoir besoin de visibilité en compétition (spec fiches 53–62 —
/// réglages graphiques + règle de vérité fiche 00).
///
/// <para>Position honnête : à la différence des réglages à dominante GPU (ombres, lancer de rayons,
/// anticrénelage…), la distance d'affichage pèse surtout sur le CPU (plus d'objets = plus d'appels de rendu).
/// <list type="bullet">
/// <item>C'est souvent le levier le plus efficace quand le CPU est le goulot (mondes ouverts notamment), et
/// baisser réduit aussi le pop-in lointain.</item>
/// <item>Elle n'aide guère quand le GPU est le goulot : dans ce cas, agir sur les réglages GPU.</item>
/// <item>Nuance compétitive : dans certains jeux, une distance élevée aide à VOIR les ennemis lointains —
/// baisser pour des images peut alors coûter en visibilité.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — c'est un arbitrage détail lointain /
/// visibilité contre charge CPU. Guidé (options du jeu) ; l'application ne modifie rien. Côté GPU, voir les
/// leviers de <see cref="GraphicsSettingsReport"/> et <see cref="ShadowQualityAdvisor"/>.</para>
/// </summary>
public static class DrawDistanceAdvisor
{
    private const string Guidance =
        " Réglage guidé (options du jeu) ; l'application ne modifie rien. La distance d'affichage pèse surtout " +
        "sur le CPU : c'est un arbitrage détail/visibilité contre charge CPU, sans promesse de FPS.";

    public static DrawDistanceAdvice Advise(
        bool cpuBoundWantsMoreFrames, bool atMaxDistance, bool competitiveNeedsVisibility)
    {
        if (competitiveNeedsVisibility)
        {
            return new DrawDistanceAdvice(DrawDistanceVerdict.KeepHighForVisibility, false,
                "Compétition où la distance d'affichage aide à voir les ennemis lointains : gardez-la haute, " +
                "ne troquez pas cette visibilité contre des images. Si le CPU est le goulot, cherchez le gain " +
                "ailleurs (autres réglages, fond de tâches, CPU)." + Guidance);
        }

        if (cpuBoundWantsMoreFrames)
        {
            return atMaxDistance
                ? new DrawDistanceAdvice(DrawDistanceVerdict.LowerFromMaxCpuLever, true,
                    "CPU limitant et distance d'affichage au maximum : la baisser est l'un des leviers CPU les " +
                    "plus efficaces (moins d'objets et d'appels de rendu), et cela réduit aussi le pop-in " +
                    "lointain. Arbitrage : moins de détail au loin." + Guidance)
                : new DrawDistanceAdvice(DrawDistanceVerdict.LowerFurtherModest, true,
                    "CPU limitant et distance d'affichage déjà réduite : la baisser encore aide, de façon plus " +
                    "modeste. Pesez le gain contre la perte de détail lointain." + Guidance);
        }

        return atMaxDistance
            ? new DrawDistanceAdvice(DrawDistanceVerdict.MaxNotCpuBoundLookElsewhere, false,
                "Distance d'affichage au maximum sans être limité par le CPU : c'est correct. Si vous manquez " +
                "d'images et que c'est le GPU le goulot, la distance d'affichage n'aidera guère — agissez sur " +
                "les réglages GPU." + Guidance)
            : new DrawDistanceAdvice(DrawDistanceVerdict.BelowMaxCanRaise, false,
                "Distance d'affichage sous le maximum et CPU non limitant : vous pouvez la monter pour plus de " +
                "détail lointain et moins de pop-in. Elle coûte surtout du CPU, surveillez donc un éventuel " +
                "goulot CPU." + Guidance);
    }
}
