namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>How the Windows pagefile (fichier d'échange) is currently configured.</summary>
public enum PagefileConfiguration
{
    /// <summary>Taille gérée automatiquement par Windows — la configuration recommandée.</summary>
    SystemManaged,

    /// <summary>Taille fixe définie manuellement par l'utilisateur.</summary>
    CustomFixed,

    /// <summary>Aucun fichier d'échange — désactivé sur tous les volumes.</summary>
    Disabled
}

/// <summary>Verdict du conseiller de fichier d'échange.</summary>
public enum PagefileVerdict
{
    /// <summary>Configuration idéale, rien à changer.</summary>
    Optimal,

    /// <summary>Configuration acceptable ; un changement n'est pas nécessaire.</summary>
    Acceptable,

    /// <summary>Configuration à risque ; un changement est recommandé.</summary>
    ActionRecommended
}

/// <summary>
/// Conseiller <b>anti-placebo</b> sur le fichier d'échange (thème mémoire, fiche 21 ; règle de
/// vérité, fiche 00). Beaucoup de « tweaks gaming » recommandent de <i>désactiver</i> le fichier
/// d'échange pour gagner des FPS. C'est un mythe : cela n'augmente pas les FPS et expose à des
/// plantages ou fermetures d'applications quand la mémoire physique est saturée. Ce conseiller
/// pousse donc la bonne pratique — laisser Windows gérer la taille — et déconseille fermement la
/// désactivation, surtout en dessous de <see cref="LowRamGib"/> Gio de RAM.
///
/// <para>Logique pure : il raisonne sur la configuration lue ailleurs (côté Windows, marqué 🔲).
/// Toute modification reste <b>guidée</b> — changer le fichier d'échange demande des droits et un
/// redémarrage, donc l'application n'y touche jamais d'elle-même ; elle explique quoi faire et
/// pourquoi. Le discours est honnête : aucune promesse de FPS.</para>
/// </summary>
public static class PagefileAdvisor
{
    /// <summary>
    /// En dessous de cette quantité de RAM (Gio), désactiver le fichier d'échange est
    /// particulièrement risqué (saturation mémoire bien plus probable).
    /// </summary>
    public const double LowRamGib = 16.0;

    /// <summary>
    /// Évalue la configuration <paramref name="configuration"/> du fichier d'échange pour une
    /// machine disposant de <paramref name="totalRamGib"/> Gio de RAM.
    /// </summary>
    /// <param name="totalRamGib">RAM physique totale en Gio. Doit être un nombre fini &gt; 0.</param>
    /// <param name="configuration">Configuration actuelle du fichier d'échange.</param>
    public static PagefileAdvice Advise(double totalRamGib, PagefileConfiguration configuration)
    {
        if (totalRamGib <= 0 || double.IsNaN(totalRamGib) || double.IsInfinity(totalRamGib))
            throw new ArgumentOutOfRangeException(nameof(totalRamGib), "La RAM totale doit être un nombre fini strictement positif.");

        bool lowRam = totalRamGib < LowRamGib;

        return configuration switch
        {
            PagefileConfiguration.Disabled => new PagefileAdvice(
                PagefileVerdict.ActionRecommended,
                ChangeRecommended: true,
                configuration,
                totalRamGib,
                Note:
                    "Le fichier d'échange est désactivé. Le désactiver « pour gagner des FPS » est un " +
                    "mythe : cela n'augmente pas les FPS et peut provoquer des plantages ou la fermeture " +
                    "brutale d'applications quand la mémoire est saturée. " +
                    (lowRam
                        ? $"Avec moins de {LowRamGib:0} Gio de RAM, le risque est élevé. "
                        : "Même avec beaucoup de RAM, un pic d'utilisation reste possible. ") +
                    "Conseil : réactiver le fichier d'échange en le laissant « géré par le système ». " +
                    "C'est un changement guidé (droits + redémarrage) ; l'application ne le fait pas à votre place."),

            PagefileConfiguration.CustomFixed => new PagefileAdvice(
                PagefileVerdict.Acceptable,
                ChangeRecommended: false,
                configuration,
                totalRamGib,
                Note:
                    "Le fichier d'échange a une taille fixe définie manuellement. C'est acceptable et ne " +
                    "pose pas de problème en soi. L'option « géré par le système » s'adapte toutefois " +
                    "automatiquement à la charge ; ne gardez une taille fixe que si vous savez pourquoi " +
                    "(aucun gain de FPS attendu dans un cas comme dans l'autre)."),

            _ => new PagefileAdvice(
                PagefileVerdict.Optimal,
                ChangeRecommended: false,
                configuration,
                totalRamGib,
                Note:
                    "Le fichier d'échange est géré par Windows : c'est la configuration recommandée. " +
                    "Laissez-la telle quelle — y toucher n'apporte aucun gain de FPS et ajoute du risque.")
        };
    }
}

/// <summary>Résultat de <see cref="PagefileAdvisor.Advise"/>.</summary>
/// <param name="Verdict">Optimal / Acceptable / ActionRecommended.</param>
/// <param name="ChangeRecommended">Vrai seulement si un changement est conseillé (fichier désactivé).</param>
/// <param name="Configuration">La configuration évaluée.</param>
/// <param name="TotalRamGib">La RAM totale prise en compte (Gio).</param>
/// <param name="Note">Explication honnête destinée à l'utilisateur.</param>
public sealed record PagefileAdvice(
    PagefileVerdict Verdict,
    bool ChangeRecommended,
    PagefileConfiguration Configuration,
    double TotalRamGib,
    string Note);
