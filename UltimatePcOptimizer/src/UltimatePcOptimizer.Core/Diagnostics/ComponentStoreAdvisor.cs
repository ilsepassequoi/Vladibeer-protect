namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur l'intérêt d'un nettoyage du magasin de composants Windows (WinSxS).</summary>
public enum ComponentStoreVerdict
{
    /// <summary>Peu ou rien à récupérer : nettoyage inutile.</summary>
    NotNeeded,
    /// <summary>Gain modéré : nettoyage optionnel.</summary>
    Marginal,
    /// <summary>Gain notable (ou recommandé par Windows) : nettoyage pertinent.</summary>
    Worthwhile
}

/// <summary>Résultat de <see cref="ComponentStoreAdvisor.Advise"/>. <see cref="Advice"/> est prêt à afficher.</summary>
public sealed record ComponentStoreAdvice(
    ComponentStoreVerdict Verdict,
    long ReclaimableBytes,
    long ActualSizeBytes,
    bool DismRecommended,
    string Advice);

/// <summary>
/// Conseille PUREMENT l'intérêt d'un nettoyage du magasin de composants Windows (WinSxS), à partir des
/// chiffres que renvoie <c>DISM /Online /Cleanup-Image /AnalyzeComponentStore</c> : la taille réelle,
/// l'espace récupérable, et l'indicateur « nettoyage recommandé » (spec fiche 30).
///
/// <para><b>Honnêteté (fiche 00) :</b> ceci ne fait qu'<i>interpréter</i> des chiffres déjà mesurés.
/// L'analyse DISM et le nettoyage lui-même (<c>/StartComponentCleanup</c>) sont des étapes Windows
/// privilégiées et restent 🔲. On énonce le vrai coût : opération lente (CPU/disque) et, une fois les
/// composants superposés supprimés, les mises à jour correspondantes ne peuvent plus être
/// désinstallées — ce n'est donc pas pleinement réversible, d'où une exécution sur confirmation
/// explicite seulement.</para>
/// </summary>
public static class ComponentStoreAdvisor
{
    /// <summary>En dessous : gain négligeable, nettoyage non conseillé.</summary>
    public const long MarginalMinBytes = 1L * 1024 * 1024 * 1024;   // 1 Gio
    /// <summary>À partir de ceci : nettoyage pertinent même sans recommandation DISM.</summary>
    public const long WorthwhileMinBytes = 5L * 1024 * 1024 * 1024; // 5 Gio

    public static ComponentStoreAdvice Advise(long actualSizeBytes, long reclaimableBytes, bool dismRecommendsCleanup)
    {
        if (actualSizeBytes < 0) throw new ArgumentOutOfRangeException(nameof(actualSizeBytes));
        if (reclaimableBytes < 0) throw new ArgumentOutOfRangeException(nameof(reclaimableBytes));

        ComponentStoreVerdict verdict =
            reclaimableBytes <= 0 ? ComponentStoreVerdict.NotNeeded :
            (dismRecommendsCleanup || reclaimableBytes >= WorthwhileMinBytes) ? ComponentStoreVerdict.Worthwhile :
            reclaimableBytes >= MarginalMinBytes ? ComponentStoreVerdict.Marginal :
            ComponentStoreVerdict.NotNeeded;

        string reclaim = CleanupConfirmation.Format(reclaimableBytes);
        string actual = CleanupConfirmation.Format(actualSizeBytes);

        const string caveat =
            " Opération lente (CPU/disque) et non pleinement réversible : une fois les composants superposés " +
            "supprimés, les mises à jour correspondantes ne peuvent plus être désinstallées. À faire sur " +
            "confirmation ; l'application ne l'exécute pas encore (étape Windows).";

        string advice = verdict switch
        {
            ComponentStoreVerdict.NotNeeded =>
                $"Peu ou pas d'espace récupérable dans le magasin de composants ({reclaim}) : un nettoyage n'en " +
                "vaut pas la peine pour l'instant.",
            ComponentStoreVerdict.Marginal =>
                $"Environ {reclaim} récupérables dans le magasin de composants (taille actuelle {actual}). " +
                "Gain modéré : le nettoyage (DISM /StartComponentCleanup) est optionnel." + caveat,
            _ =>
                $"Environ {reclaim} récupérables dans le magasin de composants (taille actuelle {actual})" +
                (dismRecommendsCleanup ? ", et Windows le recommande" : "") +
                ". Le nettoyage (DISM /StartComponentCleanup) est pertinent." + caveat,
        };

        return new ComponentStoreAdvice(verdict, reclaimableBytes, actualSizeBytes, dismRecommendsCleanup, advice);
    }
}
