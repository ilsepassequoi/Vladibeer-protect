namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de préparation de l'audit anti-placebo (mythes de « tweaks » répandus).</summary>
public enum PlaceboTweakReadiness
{
    /// <summary>Aucun des réglages placebo vérifiés n'est mal configuré : rien à défaire.</summary>
    NoPlacebosFound,
    /// <summary>Au moins un réglage placebo est présent et devrait être remis par défaut.</summary>
    RevertablePlacebosFound
}

/// <summary>Bilan composé de l'audit anti-placebo.</summary>
public sealed record PlaceboTweakAssessment(
    PlaceboTweakReadiness Readiness,
    int RevertablePlaceboCount,
    string PrimaryStep,
    string Summary);

/// <summary>
/// COMPOSE, sans rien recalculer, cinq conseillers ANTI-PLACEBO qui partagent la même sémantique — pour
/// chacun, « changement suggéré » signifie exactement « un réglage mythique est présent, remets-le par
/// défaut » : <see cref="NetworkThrottlingIndexAdvisor"/>, <see cref="Ipv6Advisor"/>,
/// <see cref="TcpAutotuningAdvisor"/>, <see cref="ReceiveSideScalingAdvisor"/> et
/// <see cref="ThreadedOptimizationAdvisor"/>. Le rapport répond à « suis-je tombé dans des tweaks placebo ? »
/// en UN niveau de préparation + un décompte + UNE étape prioritaire (spec fiches 82–85 / 53–62 + règle de
/// vérité fiche 00).
///
/// <para>Clé de lecture HONNÊTE : ici le drapeau générique « changement suggéré » de chaque conseiller
/// EST homogène — il désigne toujours un mythe à défaire (throttle réseau abaissé, IPv6 coupé, autotuning TCP
/// bridé, RSS désactivé, optimisation des threads forcée). Le rapport compte ces réglages, met en avant le
/// premier dans un ordre indicatif et reprend MOT POUR MOT son conseil déjà vérifié ; le résumé n'énumère que
/// des états et rappelle l'ordre.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> remettre un réglage placebo par défaut RETIRE un placebo — cela
/// n'ajoute AUCUN FPS ni aucun gain de latence garanti ; c'est une remise en ordre, pas une optimisation.
/// Ce n'est pas un conseiller (hors garde-fou de catalogue) mais il porte son propre test anti-promesse de
/// FPS (sur l'étape ET le résumé). L'application ne modifie rien et guide.</para>
/// </summary>
public static class PlaceboTweakReport
{
    public static PlaceboTweakAssessment Evaluate(
        NetworkThrottlingIndexAdvice networkThrottling,
        Ipv6Advice ipv6,
        TcpAutotuningAdvice tcpAutotuning,
        ReceiveSideScalingAdvice receiveSideScaling,
        ThreadedOptimizationAdvice threadedOptimization)
    {
        ArgumentNullException.ThrowIfNull(networkThrottling);
        ArgumentNullException.ThrowIfNull(ipv6);
        ArgumentNullException.ThrowIfNull(tcpAutotuning);
        ArgumentNullException.ThrowIfNull(receiveSideScaling);
        ArgumentNullException.ThrowIfNull(threadedOptimization);

        // Ordre indicatif ; pour ces cinq conseillers, ChangeSuggested == « mythe présent, à défaire ».
        (bool Change, string Advice)[] items =
        {
            (networkThrottling.ChangeSuggested, networkThrottling.Advice),
            (ipv6.ChangeSuggested, ipv6.Advice),
            (tcpAutotuning.ChangeSuggested, tcpAutotuning.Advice),
            (receiveSideScaling.ChangeSuggested, receiveSideScaling.Advice),
            (threadedOptimization.ChangeSuggested, threadedOptimization.Advice)
        };

        int count = items.Count(i => i.Change);
        PlaceboTweakReadiness readiness = count == 0
            ? PlaceboTweakReadiness.NoPlacebosFound
            : PlaceboTweakReadiness.RevertablePlacebosFound;

        string step = count == 0
            ? "Aucun des réglages placebo vérifiés (NetworkThrottlingIndex, IPv6, autotuning TCP, RSS, " +
              "optimisation des threads) n'est mal configuré : rien à défaire. Remettre un tel réglage par " +
              "défaut retire un placebo, cela n'ajoute pas de performances."
            : items.First(i => i.Change).Advice; // conseil dominant repris MOT POUR MOT

        return new PlaceboTweakAssessment(readiness, count, step,
            BuildSummary(networkThrottling, ipv6, tcpAutotuning, receiveSideScaling, threadedOptimization, count));
    }

    private static string BuildSummary(
        NetworkThrottlingIndexAdvice nt,
        Ipv6Advice ip,
        TcpAutotuningAdvice tcp,
        ReceiveSideScalingAdvice rss,
        ThreadedOptimizationAdvice to,
        int count)
    {
        string ntLabel = nt.ChangeSuggested ? "NetworkThrottlingIndex a restaurer" : "NetworkThrottlingIndex ok";
        string ipLabel = ip.ChangeSuggested ? "IPv6 a reactiver" : "IPv6 ok";
        string tcpLabel = tcp.ChangeSuggested ? "autotuning TCP a restaurer" : "autotuning TCP ok";
        string rssLabel = rss.ChangeSuggested ? "RSS a reactiver" : "RSS ok";
        string toLabel = to.ChangeSuggested ? "optim. threads a remettre sur Auto" : "optim. threads ok";

        string priority =
            nt.ChangeSuggested ? "Priorite : restaurer NetworkThrottlingIndex (defaut 10)."
            : ip.ChangeSuggested ? "Priorite : reactiver IPv6."
            : tcp.ChangeSuggested ? "Priorite : remettre l'autotuning TCP sur Normal."
            : rss.ChangeSuggested ? "Priorite : reactiver le RSS."
            : to.ChangeSuggested ? "Priorite : remettre l'optimisation des threads sur Auto."
            : "Aucun placebo detecte : rien a defaire.";

        return $"Audit anti-placebo ({count} a defaire) : {ntLabel} \u00b7 {ipLabel} \u00b7 {tcpLabel} \u00b7 " +
               $"{rssLabel} \u00b7 {toLabel}. {priority} Ordre indicatif : NetworkThrottlingIndex \u2192 IPv6 " +
               "\u2192 autotuning TCP \u2192 RSS \u2192 optim. threads. Ces reglages sont des mythes repandus : " +
               "les remettre par defaut retire un placebo, cela n'ajoute pas de performances ni de FPS.";
    }
}
