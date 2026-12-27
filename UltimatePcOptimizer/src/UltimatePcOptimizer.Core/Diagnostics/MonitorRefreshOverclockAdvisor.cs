namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>État du test de saut d'image après un surcadencement de l'écran.</summary>
public enum FrameSkipTestStatus
{
    /// <summary>Pas encore testé.</summary>
    NotTested,
    /// <summary>Test passé : aucune image répétée.</summary>
    Passed,
    /// <summary>Test échoué : l'écran répète des images (saut d'image).</summary>
    Failed
}

/// <summary>Verdict sur le surcadencement du taux de rafraîchissement de l'écran.</summary>
public enum MonitorRefreshOverclockVerdict
{
    /// <summary>Taux nominal, aucun surcadencement : rien à faire.</summary>
    NotOverclockedRunningRated,
    /// <summary>Surcadencement appliqué mais non vérifié : lancer un test de saut d'image.</summary>
    OverclockUntestedVerify,
    /// <summary>Surcadencement appliqué et test de saut d'image passé : bénéfice réel.</summary>
    OverclockVerifiedFine,
    /// <summary>Saut d'image détecté : le taux affiché n'est pas réel, redescendre.</summary>
    OverclockSkippingRevert
}

/// <summary>Bilan du surcadencement de l'écran + conseil guidé.</summary>
public sealed record MonitorRefreshOverclockAdvice(
    MonitorRefreshOverclockVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le surcadencement du taux de rafraîchissement de l'écran (taux personnalisé au-delà
/// de la valeur nominale, via le panneau du pilote ou un utilitaire de résolution personnalisée), d'après le
/// fait qu'un surcadencement est appliqué et le résultat d'un test de saut d'image (spec fiche 30 — écran +
/// règle de vérité fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Certaines dalles acceptent un surcadencement modeste proprement ; d'autres introduisent un SAUT
/// D'IMAGE : l'écran annonce le taux plus élevé mais RÉPÈTE des images, si bien qu'on n'obtient pas le
/// bénéfice (et le ressenti peut même empirer).</item>
/// <item>Le seul juge fiable est un TEST DE SAUT D'IMAGE (mire de poursuite dédiée) : s'il échoue, le chiffre
/// plus élevé est cosmétique, voire néfaste.</item>
/// <item>Surcadencement modeste seulement ; réversible (retirer la résolution personnalisée) ; dépend de la
/// dalle et du câble.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ni de gain garanti — le bénéfice est marginal,
/// dépend de la dalle, et n'existe que si l'écran affiche réellement chaque image (test de saut d'image passé).
/// Distinct de <see cref="RefreshRateSelectionAdvisor"/> (choisir le taux NOMINAL le plus élevé) et de
/// <see cref="MonitorOverdriveAdvisor"/> (temps de réponse des pixels). Réglage guidé et réversible ;
/// l'application ne modifie rien.</para>
/// </summary>
public static class MonitorRefreshOverclockAdvisor
{
    private const string Guidance =
        " Réglage guidé et réversible (panneau du pilote → résolution personnalisée ; retirer la résolution " +
        "pour revenir au taux nominal) ; l'application ne modifie rien. Bénéfice marginal et dépendant de la " +
        "dalle : aucune promesse de FPS ni de gain garanti.";

    public static MonitorRefreshOverclockAdvice Advise(bool overclockApplied, FrameSkipTestStatus testStatus)
    {
        if (!overclockApplied)
        {
            return new MonitorRefreshOverclockAdvice(MonitorRefreshOverclockVerdict.NotOverclockedRunningRated, false,
                "Écran au taux de rafraîchissement nominal, sans surcadencement : rien à faire. Un " +
                "surcadencement reste optionnel et dépend de la dalle ; si vous tentez, vérifiez-le avec un test " +
                "de saut d'image." + Guidance);
        }

        switch (testStatus)
        {
            case FrameSkipTestStatus.Passed:
                return new MonitorRefreshOverclockAdvice(MonitorRefreshOverclockVerdict.OverclockVerifiedFine, false,
                    "Surcadencement appliqué et test de saut d'image passé : l'écran affiche bien chaque image, " +
                    "le bénéfice est réel. Vous pouvez le garder." + Guidance);

            case FrameSkipTestStatus.Failed:
                return new MonitorRefreshOverclockAdvice(MonitorRefreshOverclockVerdict.OverclockSkippingRevert, true,
                    "Saut d'image détecté : l'écran annonce le taux surcadencé mais répète des images, donc ce " +
                    "taux n'est pas réel (et peut empirer le ressenti). Redescendez à un taux qui passe le test " +
                    "de saut d'image." + Guidance);

            default: // NotTested
                return new MonitorRefreshOverclockAdvice(MonitorRefreshOverclockVerdict.OverclockUntestedVerify, true,
                    "Surcadencement appliqué mais non vérifié : lancez un test de saut d'image. Si des images " +
                    "sont répétées, le taux affiché est cosmétique, voire néfaste ; s'il passe, le bénéfice est " +
                    "réel." + Guidance);
        }
    }
}
