namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le cache de shaders (dépannage des micro-saccades de compilation).</summary>
public enum ShaderCacheVerdict
{
    /// <summary>Aucun symptôme, pas de changement récent de pilote : laisser le cache tranquille.</summary>
    NoActionLeaveIt,
    /// <summary>Pilote GPU changé récemment : le cache se reconstruit, laisser chauffer (ne pas vider).</summary>
    RecentDriverRebuildInProgress,
    /// <summary>Saccades de première rencontre sans changement de pilote : vider comme dépannage réversible.</summary>
    StutterClearAsTroubleshoot
}

/// <summary>Bilan du cache de shaders + conseil guidé.</summary>
public sealed record ShaderCacheAdvice(
    ShaderCacheVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, de façon honnête, sur le cache de shaders — cache de shaders DirectX (via Nettoyage de
/// disque) ou cache du pilote GPU — d'après des symptômes de micro-saccades « à la première rencontre »
/// (compilation de shaders) et un éventuel changement récent de pilote GPU (spec thème GPU/stockage + règle
/// de vérité fiche 00). Le mythe visé : « vider le cache de shaders pour gagner des FPS / libérer de la
/// place ».
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Le cache existe justement pour ÉVITER de recompiler les shaders à chaque lancement. Le vider n'est
/// pas un gain de performance : cela force une recompilation et provoque des saccades temporaires jusqu'à sa
/// reconstruction.</item>
/// <item>Après un changement de pilote (mise à jour ou DDU), le cache est invalidé et se reconstruit : les
/// saccades de première rencontre sont alors ATTENDUES et passagères — le vider ne ferait que relancer la
/// reconstruction. Mieux vaut laisser « chauffer » sur quelques sessions.</item>
/// <item>Quand des saccades de première rencontre persistent SANS changement de pilote, un cache corrompu ou
/// obsolète peut être en cause : le vider est alors un geste de DÉPANNAGE raisonnable et réversible (il se
/// régénère), en acceptant une brève recompilation ensuite.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ; vider le cache n'est jamais présenté comme un
/// « boost ». Sur SSD sa taille est modeste : ce n'est pas une façon de libérer de la place. L'application ne
/// supprime rien ; elle oriente (cache de shaders DirectX via le Nettoyage de disque, ou l'outil du
/// fabricant du GPU), de façon réversible. Un changement récent de pilote prime sur le symptôme, car il
/// l'explique de façon bénigne.</para>
/// </summary>
public static class ShaderCacheAdvisor
{
    private const string Guidance =
        " L'application ne supprime rien : geste guidé (cache de shaders DirectX via le Nettoyage de disque, " +
        "ou l'outil du fabricant du GPU), réversible car le cache se régénère. Aucune promesse de FPS.";

    public static ShaderCacheAdvice Advise(bool stutterOnFirstEncounterReported, bool recentGpuDriverChange)
    {
        if (recentGpuDriverChange)
        {
            return new ShaderCacheAdvice(ShaderCacheVerdict.RecentDriverRebuildInProgress, false,
                "Le pilote GPU a changé récemment : le cache de shaders a été invalidé et se reconstruit. Des " +
                "micro-saccades « à la première rencontre » sont attendues et passagères le temps de cette " +
                "reconstruction. Ne videz pas le cache maintenant (vous ne feriez que relancer la " +
                "reconstruction) : laissez-le chauffer sur quelques sessions." + Guidance);
        }

        if (stutterOnFirstEncounterReported)
        {
            return new ShaderCacheAdvice(ShaderCacheVerdict.StutterClearAsTroubleshoot, true,
                "Des micro-saccades « à la première rencontre » persistent sans changement de pilote récent : un " +
                "cache de shaders corrompu ou obsolète peut être en cause. Le vider est un geste de dépannage " +
                "raisonnable et réversible (il se régénère) ; attendez-vous à une brève recompilation ensuite. " +
                "Ce n'est pas un gain de performance, mais une remise à zéro d'un cache suspect." + Guidance);
        }

        return new ShaderCacheAdvice(ShaderCacheVerdict.NoActionLeaveIt, false,
            "Aucun symptôme signalé et pas de changement de pilote récent : laissez le cache de shaders " +
            "tranquille. Il évite de recompiler les shaders à chaque lancement ; le vider « pour la perf » ou " +
            "« pour libérer de la place » est contre-productif (recompilation et saccades temporaires)." +
            Guidance);
    }
}
