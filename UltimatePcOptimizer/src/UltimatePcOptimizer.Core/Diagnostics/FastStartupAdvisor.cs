namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le Démarrage rapide de Windows (fermeture hybride / hiberboot).</summary>
public enum FastStartupVerdict
{
    /// <summary>Déjà désactivé : chaque arrêt est un vrai démarrage à froid.</summary>
    DisabledClean,
    /// <summary>Activé en environnement multi-OS (dual-boot) : à désactiver pour la fiabilité.</summary>
    EnabledDualBootDisable,
    /// <summary>Activé, un seul OS : choix optionnel (vitesse de démarrage vs vrai arrêt).</summary>
    EnabledGeneralOptional
}

/// <summary>Bilan du Démarrage rapide + conseil guidé.</summary>
public sealed record FastStartupAdvice(
    FastStartupVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur le Démarrage rapide de Windows (« fermeture hybride » / hiberboot) selon qu'il est
/// activé et qu'un autre système d'exploitation est installé (dual-boot) — spec fiches alimentation/démarrage
/// 35/40. Le Démarrage rapide garde, lors d'un « Arrêter », une session noyau hibernée pour redémarrer plus
/// vite. Ce n'est PAS un réglage de performance en jeu : c'est un compromis de FIABILITÉ.
///
/// <para>Points honnêtes :
/// <list type="bullet">
/// <item>« Arrêter » ne réinitialise alors pas tout : pilotes et périphériques USB peuvent rester dans un
/// état figé, et certains correctifs ou pilotes ne s'appliquent vraiment qu'après un VRAI redémarrage.</item>
/// <item>En dual-boot, l'état proche de la veille prolongée peut laisser une partition partagée montée de
/// façon incohérente entre systèmes — risque réel de corruption ; le désactiver est alors recommandé.</item>
/// <item>Le seul coût de la désactivation est un démarrage un peu plus lent ; il n'y a aucun gain de FPS à
/// la clé, dans un sens comme dans l'autre.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> hors dual-boot, c'est un choix d'usage, pas une « optimisation » — on
/// ne pousse pas à le désactiver pour la performance. Aucune promesse de FPS. La bascule exige des droits
/// administrateur ; l'application ne la fait pas elle-même : elle oriente, de façon guidée et réversible,
/// vers Options d'alimentation → « Choisir l'action des boutons d'alimentation ».</para>
/// </summary>
public static class FastStartupAdvisor
{
    private const string Guidance =
        " Réglage guidé : Panneau de configuration → Options d'alimentation → « Choisir l'action des boutons " +
        "d'alimentation » → « Modifier des paramètres actuellement non disponibles » → case « Activer le " +
        "démarrage rapide » (droits administrateur requis). L'application ne modifie rien. Aucune promesse de FPS.";

    public static FastStartupAdvice Advise(bool fastStartupEnabled, bool dualBootPresent)
    {
        if (!fastStartupEnabled)
        {
            return new FastStartupAdvice(FastStartupVerdict.DisabledClean, false,
                "Le Démarrage rapide est désactivé : chaque « Arrêter » est un vrai démarrage à froid, qui " +
                "réinitialise l'état des pilotes et des périphériques. Rien à faire — le seul effet est un " +
                "démarrage un peu plus lent, sans incidence sur le jeu. Aucune promesse de FPS.");
        }

        if (dualBootPresent)
        {
            return new FastStartupAdvice(FastStartupVerdict.EnabledDualBootDisable, true,
                "Le Démarrage rapide est activé alors qu'un autre système d'exploitation est présent (dual-boot) : " +
                "l'état proche de la veille prolongée peut laisser une partition partagée montée de façon " +
                "incohérente entre systèmes, avec un risque réel de corruption. Désactivez-le — c'est une " +
                "question de fiabilité, pas de performance." + Guidance);
        }

        return new FastStartupAdvice(FastStartupVerdict.EnabledGeneralOptional, false,
            "Le Démarrage rapide est activé : il accélère le démarrage en conservant une session noyau hibernée. " +
            "Inconvénient : « Arrêter » ne réinitialise pas tout — pilotes et périphériques USB peuvent rester " +
            "dans un état figé, et certains correctifs ou pilotes ne s'appliquent vraiment qu'après un vrai " +
            "redémarrage. Choix optionnel : gardez-le pour la vitesse de démarrage, ou désactivez-le si vous " +
            "constatez des soucis d'état après un arrêt (un redémarrage, lui, repart toujours à froid). Ce n'est " +
            "pas une optimisation de jeu." + Guidance);
    }
}
