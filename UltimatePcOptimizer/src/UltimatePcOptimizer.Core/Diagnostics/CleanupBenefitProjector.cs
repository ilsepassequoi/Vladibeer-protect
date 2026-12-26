namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Effet d'un nettoyage projeté sur l'état de l'espace disque.</summary>
public enum CleanupBenefit
{
    /// <summary>Le nettoyage ferait passer l'espace à « confortable ».</summary>
    CrossesToSafe,
    /// <summary>Le nettoyage améliore le verdict sans atteindre le confort.</summary>
    ImprovesVerdict,
    /// <summary>Le nettoyage ne change pas le verdict (gain insuffisant seul).</summary>
    MarginalOnly,
    /// <summary>L'espace est déjà confortable : le nettoyage n'est pas nécessaire côté espace.</summary>
    AlreadyHealthy
}

/// <summary>Projection avant/après d'un nettoyage sur l'espace disque.</summary>
public sealed record CleanupBenefitProjection(
    DiskSpaceVerdict Before,
    DiskSpaceVerdict After,
    double ReclaimableGiB,
    double FreeAfterGiB,
    CleanupBenefit Benefit,
    string Summary);

/// <summary>
/// Projette PUREMENT l'effet d'un nettoyage sur l'espace disque, en composant <see cref="DiskSpaceAdvisor"/>
/// (thème stockage, section E ; nettoyage fiche 29). Au lieu d'afficher un volume récupérable brut, cette
/// couche répond à la vraie question : ce nettoyage FAIT-IL BASCULER le verdict ? Un gain qui fait passer
/// de « critique » à « confortable » vaut la peine ; un gain qui laisse le disque critique doit être dit
/// insuffisant.
///
/// <para><b>Honnêteté (fiche 00) :</b> ne supprime rien (le volume récupérable est estimé ailleurs) ; ne
/// survend pas — si le nettoyage ne change pas le verdict, le dit franchement et oriente vers la
/// désinstallation ou le déplacement de jeux ; jamais de gain de FPS. Le volume réellement récupérable et
/// la suppression restent côté Windows 🔲.</para>
/// </summary>
public static class CleanupBenefitProjector
{
    public static CleanupBenefitProjection Project(double freeGiB, double totalGiB, double reclaimableGiB)
    {
        if (reclaimableGiB < 0 || double.IsNaN(reclaimableGiB) || double.IsInfinity(reclaimableGiB))
            throw new ArgumentOutOfRangeException(nameof(reclaimableGiB), "Le volume récupérable doit être un nombre fini positif ou nul.");

        // DiskSpaceAdvisor.Advise valide free/total (fini, > 0, free ≤ total).
        var before = DiskSpaceAdvisor.Advise(freeGiB, totalGiB).Verdict;

        var freeAfter = Math.Min(totalGiB, freeGiB + reclaimableGiB);
        var after = DiskSpaceAdvisor.Advise(freeAfter, totalGiB).Verdict;

        var reclaim = Math.Round(reclaimableGiB, 1);
        var freeAfterRounded = Math.Round(freeAfter, 1);

        CleanupBenefit benefit;
        if (before == DiskSpaceVerdict.Healthy)
            benefit = CleanupBenefit.AlreadyHealthy;
        else if (after == DiskSpaceVerdict.Healthy)
            benefit = CleanupBenefit.CrossesToSafe;
        else if (Rank(after) < Rank(before))
            benefit = CleanupBenefit.ImprovesVerdict;
        else
            benefit = CleanupBenefit.MarginalOnly;

        return new CleanupBenefitProjection(before, after, reclaim, freeAfterRounded, benefit,
            Summary(benefit, before, after, reclaim, freeAfterRounded));
    }

    private static int Rank(DiskSpaceVerdict v) => v switch
    {
        DiskSpaceVerdict.Healthy => 0,
        DiskSpaceVerdict.Low => 1,
        _ => 2 // Critical
    };

    private static string Fr(DiskSpaceVerdict v) => v switch
    {
        DiskSpaceVerdict.Healthy => "confortable",
        DiskSpaceVerdict.Low => "bas",
        _ => "critique"
    };

    private static string Summary(
        CleanupBenefit benefit, DiskSpaceVerdict before, DiskSpaceVerdict after, double reclaim, double freeAfter) =>
        benefit switch
        {
            CleanupBenefit.AlreadyHealthy =>
                $"Espace déjà confortable : le nettoyage libérerait environ {reclaim:0.#} Gio mais n'est pas " +
                "nécessaire côté espace.",
            CleanupBenefit.CrossesToSafe =>
                $"Le nettoyage (~{reclaim:0.#} Gio) ferait passer l'espace de « {Fr(before)} » à « confortable » " +
                $"({freeAfter:0.#} Gio libres) : gain utile, à faire (nettoyage guidé). Pas un gain de FPS.",
            CleanupBenefit.ImprovesVerdict =>
                $"Le nettoyage (~{reclaim:0.#} Gio) améliorerait l'espace de « {Fr(before)} » à « {Fr(after)} » " +
                $"({freeAfter:0.#} Gio libres), sans encore atteindre le confort : compléter par une " +
                "désinstallation ou un déplacement de jeux volumineux.",
            _ =>
                $"Le nettoyage (~{reclaim:0.#} Gio) ne change pas le verdict (« {Fr(before)} ») : insuffisant seul. " +
                "Désinstaller ou déplacer des jeux volumineux pour regagner de la marge."
        };
}
