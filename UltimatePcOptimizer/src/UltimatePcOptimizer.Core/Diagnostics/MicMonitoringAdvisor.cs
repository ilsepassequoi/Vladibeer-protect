namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur l'écoute de contrôle (audio monitoring) du micro dans le logiciel de diffusion.</summary>
public enum MicMonitoringVerdict
{
    /// <summary>Écho / effet larsen entendu : résoudre (casque + couper le retour, la voix part déjà au flux).</summary>
    ResolveEchoFeedback,
    /// <summary>Écoute active sur haut-parleurs ouverts : risque de larsen + latence, la désactiver ou passer au casque.</summary>
    DisableMonitoringOnSpeakers,
    /// <summary>Écoute active au casque : correct pour régler ses filtres (légère latence logicielle). À garder si utile.</summary>
    MonitoringOnHeadphonesFine,
    /// <summary>Écoute désactivée : défaut sûr ; la voix part quand même au flux. À activer (casque) seulement pour régler.</summary>
    MonitoringOffNormal
}

/// <summary>Bilan de l'écoute de contrôle du micro + conseil guidé.</summary>
public sealed record MicMonitoringAdvice(
    MicMonitoringVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur l'ÉCOUTE DE CONTRÔLE du micro (audio monitoring dans OBS/Streamlabs : « Désactivé » /
/// « Moniteur seul » / « Moniteur et sortie ») — d'après que l'écoute soit active, que la sortie soit un CASQUE
/// ou des HAUT-PARLEURS ouverts, et qu'un écho / effet larsen soit entendu — spec fiche 71 (capture/diffusion)
/// + règle de vérité fiche 00.
///
/// <para>Position honnête : l'écoute de contrôle sert à s'ENTENDRE soi-même pour vérifier ses filtres, ses
/// niveaux et la position du micro — elle ne change RIEN à ce qu'entendent les spectateurs (la voix part au
/// flux même écoute désactivée). Elle a deux coûts : une LATENCE logicielle (léger décalage, vite gênant) et,
/// sur des haut-parleurs ouverts, un risque de BOUCLE DE RETOUR (larsen) quand le son monitoré est repris par
/// le micro. Le casque est la condition d'une écoute sûre.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — c'est le confort de réglage de la voix, pas une
/// question de performance. Distinct de <see cref="AudioExclusiveModeAdvisor"/> (mode exclusif/partagé WASAPI de
/// Windows) et de la chaîne de filtres (<see cref="MicFilterChainReport"/>) qu'elle sert à régler. Réglage guidé
/// (propriétés audio avancées d'OBS/Streamlabs), réversible ; l'application ne modifie rien.</para>
/// </summary>
public static class MicMonitoringAdvisor
{
    private const string Guidance =
        " Réglage guidé (propriétés audio avancées d'OBS/Streamlabs), réversible ; l'application ne modifie rien. " +
        "Il s'agit du confort de réglage de la voix, pas de performance : aucune promesse de FPS.";

    public static MicMonitoringAdvice Advise(
        bool monitoringEnabled,
        bool usingHeadphones,
        bool echoOrFeedbackHeard)
    {
        if (monitoringEnabled)
        {
            if (echoOrFeedbackHeard)
            {
                return new MicMonitoringAdvice(MicMonitoringVerdict.ResolveEchoFeedback, true,
                    "Un écho ou un effet larsen est entendu : le plus souvent l'écoute de contrôle passe par des " +
                    "haut-parleurs (repris par le micro) ou la voix est routée deux fois. Passez au casque et " +
                    "mettez le micro sur « Désactivé » (votre voix part déjà au flux, inutile de vous écouter en " +
                    "direct) ; n'utilisez « Moniteur seul » qu'au casque." + Guidance);
            }

            return usingHeadphones
                ? new MicMonitoringAdvice(MicMonitoringVerdict.MonitoringOnHeadphonesFine, false,
                    "Écoute de contrôle active au casque : c'est correct pour vérifier vos filtres et vos niveaux. " +
                    "À garder si vous la trouvez utile, en gardant en tête la légère latence logicielle (un retour " +
                    "décalé peut gêner l'élocution)." + Guidance)
                : new MicMonitoringAdvice(MicMonitoringVerdict.DisableMonitoringOnSpeakers, true,
                    "Écoute de contrôle active sur des haut-parleurs ouverts : risque de boucle de retour (larsen) " +
                    "quand le son est repris par le micro, en plus de la latence. Désactivez-la (« Désactivé ») ou " +
                    "passez au casque ; votre voix part de toute façon au flux." + Guidance);
        }

        return new MicMonitoringAdvice(MicMonitoringVerdict.MonitoringOffNormal, false,
            "Écoute de contrôle désactivée : c'est le défaut sûr. Votre voix part quand même au flux. Activez-la " +
            "(au casque uniquement, sur « Moniteur seul ») seulement si vous avez besoin de vous entendre pour " +
            "régler vos filtres ou votre position de micro." + Guidance);
    }
}
