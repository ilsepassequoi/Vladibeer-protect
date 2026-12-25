namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict anti-placebo sur l'indexation Windows Search (service WSearch).</summary>
public enum SearchIndexingVerdict
{
    /// <summary>Indexation arrêtée : la recherche fonctionne encore mais plus lentement.</summary>
    Disabled,
    /// <summary>Indexation active, aucun problème : à laisser (la désactiver est un placebo).</summary>
    RunningLeaveIt,
    /// <summary>Active + pic soutenu sur SSD : le plus souvent transitoire ; au besoin réduire l'étendue indexée.</summary>
    RunningThrashingSsdNarrow,
    /// <summary>Active + pic soutenu sur disque mécanique : réduire l'étendue (ou manuel) peut se justifier.</summary>
    RunningThrashingHddReasonable
}

/// <summary>Bilan de l'indexation Windows Search + conseil guidé.</summary>
public sealed record SearchIndexingAdvice(
    SearchIndexingVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, de façon ANTI-PLACEBO, sur l'indexation Windows Search (service WSearch) — spec
/// fiche 33 (politique de services) + règle de vérité fiche 00. L'indexation accélère la recherche du menu
/// Démarrer, de l'Explorateur et d'Outlook en maintenant un index des fichiers. « Désactiver l'indexation
/// pour gagner des FPS » est un réglage placebo répandu.
///
/// <para>Position honnête, distincte du cas SysMain :
/// <list type="bullet">
/// <item>La désactiver a un VRAI inconvénient concret : la recherche devient nettement plus lente (balayage à
/// la volée au lieu de l'index) — ce n'est pas « gratuit ».</item>
/// <item>Son coût CPU/disque est surtout PONCTUEL (réindexation après de grosses modifications) et se produit
/// pendant l'inactivité ; sur SSD l'impact courant est faible.</item>
/// <item>Face à un pic soutenu, la bonne réponse n'est généralement pas de tout désactiver mais de RÉDUIRE
/// l'étendue indexée (retirer les gros dossiers volatils) — un compromis ciblé.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; on ne pousse jamais à désactiver « pour la
/// perf ». WSearch est un service : l'écriture réelle du type de démarrage passe par le portail de sûreté de
/// rétrogradation de service (<c>ServiceDemotionGate</c>) et reste côté Windows ; ce conseiller ne fait
/// qu'orienter (service ou Options d'indexation), de façon guidée et réversible. Entrées booléennes toujours
/// valides : pas d'état « inconnu ».</para>
/// </summary>
public static class SearchIndexingAdvisor
{
    private const string Guidance =
        " Réglages guidés : Options d'indexation (étendue des emplacements) ou le service WSearch (bascule par " +
        "le portail de sûreté de rétrogradation, administrateur). L'application ne modifie rien. " +
        "Aucune promesse de FPS.";

    public static SearchIndexingAdvice Advise(
        bool searchIndexerRunning, bool systemDriveIsSsd, bool sustainedIndexingThrashObserved)
    {
        if (!searchIndexerRunning)
        {
            return new SearchIndexingAdvice(SearchIndexingVerdict.Disabled, false,
                "L'indexation Windows Search est arrêtée : la recherche (menu Démarrer, Explorateur, Outlook) " +
                "fonctionne encore mais plus lentement, par balayage à la volée. Si vous utilisez souvent la " +
                "recherche, réactivez-la ; son état ne change rien aux FPS." );
        }

        if (!sustainedIndexingThrashObserved)
        {
            string ssdNote = systemDriveIsSsd
                ? " Sur SSD, l'impact courant est faible."
                : " Sur disque mécanique, limitez l'étendue indexée aux dossiers utiles plutôt que de tout désactiver.";
            return new SearchIndexingAdvice(SearchIndexingVerdict.RunningLeaveIt, false,
                "L'indexation tourne et aucun problème n'est observé : laissez-la active. La désactiver « pour " +
                "gagner des FPS » est un placebo, sans gain fiable en jeu, et ralentit nettement la recherche ; " +
                "son coût est surtout ponctuel et pendant l'inactivité." + ssdNote + Guidance);
        }

        if (systemDriveIsSsd)
        {
            return new SearchIndexingAdvice(SearchIndexingVerdict.RunningThrashingSsdNarrow, false,
                "Un pic d'indexation soutenu est le plus souvent TRANSITOIRE (réindexation après une grosse " +
                "modification de fichiers ou une mise à jour) et se calme de lui-même ; sur SSD, laissez-le " +
                "finir. S'il revient sans cesse, RÉDUISEZ l'étendue indexée (retirez les gros dossiers volatils) " +
                "plutôt que de tout désactiver — ce n'est pas un gain de FPS." + Guidance);
        }

        return new SearchIndexingAdvice(SearchIndexingVerdict.RunningThrashingHddReasonable, true,
            "Sur disque mécanique, une indexation qui thrash durablement est un cas où réduire l'étendue indexée " +
            "(ou passer le service en manuel) peut se justifier et se tester, réversible. C'est un soulagement du " +
            "disque dans ce cas précis, pas un gain de FPS — et la recherche deviendra plus lente sur ce qui " +
            "n'est plus indexé." + Guidance);
    }
}
