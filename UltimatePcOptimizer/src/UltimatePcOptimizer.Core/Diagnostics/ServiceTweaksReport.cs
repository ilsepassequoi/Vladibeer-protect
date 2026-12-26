namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict global sur les « réglages de services » souvent bricolés par les optimiseurs.</summary>
public enum ServiceTweaksReadiness
{
    /// <summary>Aucun service ne mérite d'être touché : les laisser tels quels.</summary>
    LeaveThemAlone,
    /// <summary>Au moins un point mérite un examen — pour une raison autre que les FPS.</summary>
    SomeActionWarranted
}

/// <summary>Synthèse des réglages de services + l'action la plus utile (le cas échéant).</summary>
public sealed record ServiceTweaksResult(
    ServiceTweaksReadiness Readiness,
    int ChangesWarranted,
    SysMainVerdict SysMainVerdict,
    SearchIndexingVerdict SearchIndexingVerdict,
    TelemetryServiceVerdict TelemetryVerdict,
    string PrimaryStep,
    string Summary);

/// <summary>
/// Compose PUREMENT les trois conseillers anti-placebo qui portent sur des SERVICES Windows souvent
/// « désactivés pour gagner des FPS » — SysMain (<see cref="SysMainAdvisor"/>), indexation Windows Search
/// (<see cref="SearchIndexingAdvisor"/>) et télémétrie DiagTrack (<see cref="TelemetryServiceAdvisor"/>) — en
/// UNE réponse « dois-je toucher à mes services ? » et UNE action prioritaire, à l'image de
/// <see cref="NetworkReadinessReport"/>. Ce rapport ne recalcule rien : il reçoit les trois conseils déjà
/// produits et les agrège.
///
/// <para>Chez ces trois conseillers, <c>ChangeSuggested</c> partage une sémantique COHÉRENTE : il n'est vrai
/// que lorsqu'une VRAIE raison d'agir existe — thrash disque soutenu sur disque mécanique (SysMain,
/// indexation) ou priorité de confidentialité exprimée (télémétrie) — jamais « pour la performance ». Le
/// rapport s'appuie là-dessus : il distingue le petit nombre de points réellement actionnables du reste,
/// qu'il faut laisser tranquille.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> message central ANTI-PLACEBO — AUCUN de ces réglages de services
/// n'augmente les FPS ; une éventuelle action tient à une autre raison (fiabilité du disque ou
/// confidentialité). L'étape prioritaire REPREND mot pour mot le conseil du sous-axe actionnable dominant
/// (ordre : fiabilité du stockage d'abord — SysMain puis indexation —, puis confidentialité) ; quand rien
/// n'est actionnable, le rapport le dit explicitement et invite à ne rien désactiver. Rien n'est appliqué
/// (bascules de services via le portail de sûreté de rétrogradation, administrateur).</para>
/// </summary>
public static class ServiceTweaksReport
{
    public static ServiceTweaksResult Evaluate(
        SysMainAdvice sysMain,
        SearchIndexingAdvice searchIndexing,
        TelemetryServiceAdvice telemetry)
    {
        ArgumentNullException.ThrowIfNull(sysMain);
        ArgumentNullException.ThrowIfNull(searchIndexing);
        ArgumentNullException.ThrowIfNull(telemetry);

        int warranted =
            (sysMain.ChangeSuggested ? 1 : 0) +
            (searchIndexing.ChangeSuggested ? 1 : 0) +
            (telemetry.ChangeSuggested ? 1 : 0);

        var readiness = warranted == 0
            ? ServiceTweaksReadiness.LeaveThemAlone
            : ServiceTweaksReadiness.SomeActionWarranted;

        // Point actionnable dominant → une seule étape prioritaire, reprise verbatim.
        // Ordre : fiabilité du stockage (SysMain, indexation) avant confidentialité (télémétrie).
        string step;
        if (warranted == 0)
            step = "Laissez vos services tranquilles : aucun de ces réglages (SysMain, indexation Windows " +
                "Search, télémétrie) n'augmente les images par seconde. Les désactiver « pour la perf » est un " +
                "placebo ; chacun est à un état sensé.";
        else if (sysMain.ChangeSuggested)
            step = sysMain.Advice;
        else if (searchIndexing.ChangeSuggested)
            step = searchIndexing.Advice;
        else
            step = telemetry.Advice;

        return new ServiceTweaksResult(readiness, warranted, sysMain.Verdict, searchIndexing.Verdict,
            telemetry.Verdict, step,
            BuildSummary(readiness, warranted, sysMain.Verdict, searchIndexing.Verdict, telemetry.Verdict));
    }

    private static string BuildSummary(
        ServiceTweaksReadiness readiness,
        int warranted,
        SysMainVerdict sysMain,
        SearchIndexingVerdict searchIndexing,
        TelemetryServiceVerdict telemetry)
    {
        var verdict = readiness == ServiceTweaksReadiness.LeaveThemAlone
            ? "Services à laisser tels quels"
            : $"Services : {warranted} point(s) à examiner";
        return $"{verdict} — SysMain {sysMain}, indexation {searchIndexing}, télémétrie {telemetry}. Aucun de " +
            "ces réglages n'augmente les FPS ; une action éventuelle tient à une autre raison (fiabilité du " +
            "disque ou confidentialité), pas à la performance en jeu.";
    }
}
