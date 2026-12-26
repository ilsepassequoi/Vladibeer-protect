namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>État de l'espace libre d'un disque.</summary>
public enum DiskSpaceVerdict
{
    /// <summary>Espace libre confortable.</summary>
    Healthy,

    /// <summary>Espace libre bas : à surveiller, libérer de la place est conseillé.</summary>
    Low,

    /// <summary>Espace libre critique : risque de blocage (mises à jour, cache, fichier d'échange).</summary>
    Critical
}

/// <summary>
/// Conseiller sur l'espace libre d'un disque (thème stockage, section E). Honnête et sans placebo :
/// un disque système ou de jeu presque plein ne coûte pas « des FPS » en soi, mais un espace très
/// réduit peut <b>empêcher les mises à jour Windows</b>, <b>bloquer l'écriture des caches de
/// shaders</b> (d'où des micro-saccades et des recompilations) et <b>gêner la croissance du fichier
/// d'échange</b>. Sur SSD, très peu d'espace libre peut aussi réduire les performances d'écriture.
///
/// <para>Logique pure : elle raisonne sur des octets libres/totaux lus ailleurs (côté Windows,
/// marqué 🔲). Toute libération d'espace reste <b>guidée</b> (voir le nettoyage, fiche 29) ; ce
/// conseiller ne supprime rien. Le discours n'annonce jamais de gain de FPS.</para>
/// </summary>
public static class DiskSpaceAdvisor
{
    /// <summary>En dessous de ce pourcentage libre, l'espace est critique.</summary>
    public const double CriticalFreePercent = 5.0;

    /// <summary>En dessous de cette quantité libre (Gio), l'espace est critique quel que soit le pourcentage.</summary>
    public const double CriticalFreeGiB = 10.0;

    /// <summary>En dessous de ce pourcentage libre (sans être critique), l'espace est bas.</summary>
    public const double LowFreePercent = 15.0;

    /// <summary>En dessous de cette quantité libre (Gio, sans être critique), l'espace est bas.</summary>
    public const double LowFreeGiB = 25.0;

    /// <summary>Évalue l'espace libre d'un disque.</summary>
    /// <param name="freeGiB">Espace libre en Gio (≥ 0, fini, ≤ <paramref name="totalGiB"/>).</param>
    /// <param name="totalGiB">Capacité totale en Gio (&gt; 0, finie).</param>
    public static DiskSpaceAdvice Advise(double freeGiB, double totalGiB)
    {
        if (totalGiB <= 0 || double.IsNaN(totalGiB) || double.IsInfinity(totalGiB))
            throw new ArgumentOutOfRangeException(nameof(totalGiB), "La capacité totale doit être un nombre fini strictement positif.");
        if (freeGiB < 0 || double.IsNaN(freeGiB) || double.IsInfinity(freeGiB))
            throw new ArgumentOutOfRangeException(nameof(freeGiB), "L'espace libre doit être un nombre fini positif ou nul.");
        if (freeGiB > totalGiB)
            throw new ArgumentOutOfRangeException(nameof(freeGiB), "L'espace libre ne peut pas dépasser la capacité totale.");

        double percent = freeGiB / totalGiB * 100.0;

        DiskSpaceVerdict verdict =
            (percent < CriticalFreePercent || freeGiB < CriticalFreeGiB) ? DiskSpaceVerdict.Critical
            : (percent < LowFreePercent || freeGiB < LowFreeGiB) ? DiskSpaceVerdict.Low
            : DiskSpaceVerdict.Healthy;

        string advice = verdict switch
        {
            DiskSpaceVerdict.Critical =>
                $"Espace libre critique ({freeGiB:0.#} Gio, {percent:0.#} %). Un disque presque plein peut " +
                "empêcher les mises à jour Windows, bloquer l'écriture des caches de shaders (micro-saccades, " +
                "recompilations) et gêner le fichier d'échange. Libérez de la place en priorité (nettoyage guidé, " +
                "désinstallation, déplacement de jeux). Ce n'est pas un gain de FPS, mais cela évite des blocages.",
            DiskSpaceVerdict.Low =>
                $"Espace libre bas ({freeGiB:0.#} Gio, {percent:0.#} %). Rien de bloquant dans l'immédiat, mais " +
                "il est conseillé de regagner de la marge (nettoyage guidé, déplacement de jeux volumineux) pour " +
                "les mises à jour et les caches. Aucun effet sur les FPS.",
            _ =>
                $"Espace libre confortable ({freeGiB:0.#} Gio, {percent:0.#} %). Rien à faire."
        };

        return new DiskSpaceAdvice(verdict, freeGiB, totalGiB, percent, advice);
    }
}

/// <summary>Résultat de <see cref="DiskSpaceAdvisor.Advise"/>.</summary>
/// <param name="Verdict">Healthy / Low / Critical.</param>
/// <param name="FreeGiB">Espace libre pris en compte (Gio).</param>
/// <param name="TotalGiB">Capacité totale prise en compte (Gio).</param>
/// <param name="FreePercent">Pourcentage d'espace libre calculé.</param>
/// <param name="Advice">Explication honnête, guidée, destinée à l'utilisateur.</param>
public sealed record DiskSpaceAdvice(
    DiskSpaceVerdict Verdict,
    double FreeGiB,
    double TotalGiB,
    double FreePercent,
    string Advice);
