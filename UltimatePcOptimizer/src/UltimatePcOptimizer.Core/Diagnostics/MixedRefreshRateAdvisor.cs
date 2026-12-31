namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur des écrans multiples réglés à des fréquences de rafraîchissement différentes.</summary>
public enum MixedRefreshRateVerdict
{
    /// <summary>Un seul écran actif : aucune discordance de fréquence entre écrans. Rien à faire.</summary>
    SingleMonitorNoIssue,
    /// <summary>Plusieurs écrans mais à la même fréquence : pas de discordance. À garder.</summary>
    RatesMatchedNoIssue,
    /// <summary>Fréquences différentes ET microsaccades observées : aligner les fréquences ou désactiver le second.</summary>
    AlignRefreshOrDisableSecondary,
    /// <summary>Fréquences différentes mais aucun symptôme : géré par les pilotes récents ; à surveiller.</summary>
    MismatchNoSymptomWatch
}

/// <summary>Bilan des fréquences de rafraîchissement multi-écrans + conseil guidé.</summary>
public sealed record MixedRefreshRateAdvice(
    MixedRefreshRateVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur une configuration MULTI-ÉCRANS où les écrans tournent à des FRÉQUENCES DE
/// RAFRAÎCHISSEMENT DIFFÉRENTES (p. ex. 144 Hz + 60 Hz) — d'après qu'il y ait plusieurs écrans actifs, que
/// leurs fréquences diffèrent, et que des MICROSACCADES périodiques soient observées sur l'écran principal
/// pendant le jeu — spec fiche 23 (écran/affichage) + règle de vérité fiche 00.
///
/// <para>Position honnête, prudente : sur CERTAINES configurations GPU/pilotes, un écran secondaire à une
/// fréquence discordante (un 60 Hz à côté d'un 144 Hz) peut provoquer des saccades périodiques sur le principal.
/// Mais ce n'est PAS systématique : les pilotes récents gèrent le cas sur la plupart du matériel. On ne suggère
/// donc un changement que si le SYMPTÔME (microsaccades) est réellement présent, et on invite à VÉRIFIER si le
/// réglage le fait disparaître plutôt que d'affirmer une cause.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — il s'agit de régularité d'affichage (frame
/// pacing) sur l'écran principal, pas d'un gain de cadence. Aucun réglage « placebo » : conseil donné seulement
/// sur symptôme, présenté comme dépendant du matériel/pilote et à confirmer. Distinct de
/// <see cref="RefreshRateAdvisor"/> (régler UN écran à son maximum) et de <see cref="MultiPlaneOverlayAdvisor"/>
/// (composition MPO du bureau). Réglage guidé (paramètres d'affichage de Windows / panneau du pilote),
/// réversible ; l'application ne modifie rien.</para>
/// </summary>
public static class MixedRefreshRateAdvisor
{
    private const string Guidance =
        " Réglage guidé (paramètres d'affichage de Windows / panneau du pilote), réversible ; l'application ne " +
        "modifie rien. Il s'agit de la régularité d'affichage sur l'écran principal, pas d'un gain de cadence : " +
        "aucune promesse de FPS.";

    public static MixedRefreshRateAdvice Advise(
        bool multipleMonitorsActive,
        bool refreshRatesDiffer,
        bool microStutterObserved)
    {
        if (!multipleMonitorsActive)
        {
            return new MixedRefreshRateAdvice(MixedRefreshRateVerdict.SingleMonitorNoIssue, false,
                "Un seul écran est actif : il n'y a pas de discordance de fréquence entre écrans à craindre. " +
                "Rien à faire ici (pour régler cet écran à sa fréquence maximale, voir RefreshRateAdvisor)." + Guidance);
        }

        if (!refreshRatesDiffer)
        {
            return new MixedRefreshRateAdvice(MixedRefreshRateVerdict.RatesMatchedNoIssue, false,
                "Plusieurs écrans sont actifs mais tous à la même fréquence de rafraîchissement : aucune " +
                "discordance. À garder tel quel." + Guidance);
        }

        return microStutterObserved
            ? new MixedRefreshRateAdvice(MixedRefreshRateVerdict.AlignRefreshOrDisableSecondary, true,
                "Les écrans tournent à des fréquences différentes ET des microsaccades périodiques sont " +
                "observées sur l'écran principal : sur certaines configurations GPU/pilotes, un secondaire " +
                "discordant (un 60 Hz à côté d'un 144 Hz) peut en être la cause. Essayez d'aligner le secondaire " +
                "sur la fréquence du principal, de mettre à jour le pilote GPU, ou de désactiver le secondaire " +
                "pendant le jeu, puis vérifiez si les saccades disparaissent." + Guidance)
            : new MixedRefreshRateAdvice(MixedRefreshRateVerdict.MismatchNoSymptomWatch, false,
                "Les écrans tournent à des fréquences différentes mais aucune microsaccade n'est observée : les " +
                "pilotes récents gèrent ce cas sur la plupart du matériel, rien à changer. Si des saccades " +
                "périodiques apparaissent plus tard, aligner les fréquences (ou désactiver le secondaire pendant " +
                "le jeu) est la première chose à essayer." + Guidance);
    }
}
