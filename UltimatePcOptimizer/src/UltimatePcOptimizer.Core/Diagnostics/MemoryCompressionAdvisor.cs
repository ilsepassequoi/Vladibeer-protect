namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la compression de la mémoire de Windows (MMAgent).</summary>
public enum MemoryCompressionVerdict
{
    /// <summary>Activée (défaut) : à laisser — le coût CPU est bien moindre qu'un défaut de page disque.</summary>
    EnabledDefaultHealthy,
    /// <summary>Désactivée avec RAM confortable : impact faible, le défaut reste « activée ».</summary>
    DisabledAmpleRamLowImpact,
    /// <summary>Désactivée avec RAM tendue : à réactiver (sinon plus de pagination disque).</summary>
    DisabledConstrainedReenable
}

/// <summary>Bilan de la compression mémoire + conseil guidé.</summary>
public sealed record MemoryCompressionAdvice(
    MemoryCompressionVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, de façon anti-placebo, sur la COMPRESSION DE LA MÉMOIRE de Windows (gérée par MMAgent /
/// SysMain), d'après son état et la présence d'une marge de RAM confortable pour la charge (spec fiche 00 —
/// anti-placebo, thème mémoire). La compression compacte des pages EN RAM pour éviter de PAGINER sur le
/// disque.
///
/// <para>Position honnête — débunke « désactiver la compression mémoire pour gagner des FPS / libérer le CPU » :
/// <list type="bullet">
/// <item>Le coût CPU de la compression est bien moindre qu'un défaut de page vers le disque : la laisser
/// activée (défaut) est le bon choix.</item>
/// <item>Avec une RAM confortable, la compression s'active peu : la désactiver ne change quasiment rien (ce
/// n'était pas un vrai gain) ; revenir au défaut est raisonnable mais à faible enjeu.</item>
/// <item>Avec une RAM tendue, la désactiver est le PIRE cas : Windows pagine davantage sur le disque →
/// saccades. À réactiver.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; cadré en arbitrage CPU/disque. Distinct de
/// <see cref="PagefileAdvisor"/> (fichier d'échange disque), de <see cref="MemoryCapacityAdvisor"/> (quantité
/// de RAM) et de <see cref="SysMainAdvisor"/> (service de préchargement). Le changement n'est suggéré que
/// lorsque la compression est désactivée ET la RAM tendue. Réglage guidé (PowerShell <c>Enable-MMAgent -mc</c>,
/// administrateur, réversible) ; l'application ne modifie rien. Entrées booléennes toujours valides.</para>
/// </summary>
public static class MemoryCompressionAdvisor
{
    private const string Guidance =
        " Réglage guidé (PowerShell administrateur : Enable-MMAgent -mc pour réactiver, réversible) ; " +
        "l'application ne modifie rien. Aucune promesse de FPS.";

    public static MemoryCompressionAdvice Advise(bool memoryCompressionEnabled, bool amplePhysicalMemoryForWorkload)
    {
        if (memoryCompressionEnabled)
        {
            return new MemoryCompressionAdvice(MemoryCompressionVerdict.EnabledDefaultHealthy, false,
                "La compression de la mémoire est activée (le défaut de Windows) : elle compacte des pages en " +
                "RAM pour éviter de paginer sur le disque, et son coût CPU est bien moindre qu'un défaut de page " +
                "disque. Laissez-la activée." + Guidance);
        }

        if (amplePhysicalMemoryForWorkload)
        {
            return new MemoryCompressionAdvice(MemoryCompressionVerdict.DisabledAmpleRamLowImpact, false,
                "La compression de la mémoire est désactivée, mais votre RAM est confortable pour la charge : " +
                "la compression s'activerait peu, donc l'avoir désactivée ne change quasiment rien (ce n'était " +
                "pas un vrai gain). Revenir au défaut (activée) est raisonnable, mais à faible enjeu." + Guidance);
        }

        return new MemoryCompressionAdvice(MemoryCompressionVerdict.DisabledConstrainedReenable, true,
            "La compression de la mémoire est désactivée ET votre RAM est tendue pour la charge : c'est le pire " +
            "cas. Sans compression, Windows pagine davantage sur le disque, ce qui provoque des saccades. " +
            "Réactivez-la (retour au défaut)." + Guidance);
    }
}
