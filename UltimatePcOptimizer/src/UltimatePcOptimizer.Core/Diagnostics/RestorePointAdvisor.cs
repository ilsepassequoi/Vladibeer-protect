namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Fraîcheur du dernier point de restauration système.</summary>
public enum RestorePointFreshness
{
    /// <summary>Aucun point de restauration détecté (ou horodatage non fiable).</summary>
    None,
    /// <summary>Ancien (au-delà de la fenêtre « vieillissant »).</summary>
    Stale,
    /// <summary>Vieillissant (au-delà d'un jour, dans la semaine).</summary>
    Aging,
    /// <summary>Récent (moins d'un jour).</summary>
    Fresh
}

/// <summary>Bilan de fraîcheur du point de restauration + conseil.</summary>
public sealed record RestorePointAssessment(
    RestorePointFreshness Freshness,
    bool ShouldCreateBeforeChanges,
    string Guidance);

/// <summary>
/// Juge PUREMENT la fraîcheur du dernier point de restauration système et, si l'on s'apprête à appliquer
/// des changements, dit s'il faut en créer un d'abord (spec fiches 99/100, règle de vérité : réversible).
/// L'application crée déjà un point avant chaque lot ; ce conseiller donne la lecture honnête de l'état et
/// confirme le filet de sécurité.
///
/// <para><b>Honnêteté (fiche 00) :</b> un horodatage dans le futur (horloge incohérente) n'est pas pris
/// pour argent comptant — il est traité comme « aucun point fiable » plutôt que comme « récent » ; un point
/// récent (moins d'un jour) suffit avant d'appliquer, inutile d'en empiler ; l'application ne supprime
/// jamais de point de restauration. Fenêtres documentées.</para>
/// </summary>
public static class RestorePointAdvisor
{
    /// <summary>En deçà, le point est « récent ».</summary>
    public const double FreshWithinHours = 24.0;

    /// <summary>En deçà (au-delà de « récent »), le point est « vieillissant ».</summary>
    public const double AgingWithinDays = 7.0;

    public static RestorePointAssessment Assess(DateTimeOffset? lastRestorePoint, DateTimeOffset now, bool aboutToApplyChanges)
    {
        RestorePointFreshness freshness;
        string ageText;

        if (lastRestorePoint is null || lastRestorePoint.Value > now)
        {
            freshness = RestorePointFreshness.None;
            ageText = lastRestorePoint is null
                ? "Aucun point de restauration détecté."
                : "Horodatage du point de restauration incohérent (dans le futur) : non fiable.";
        }
        else
        {
            var age = now - lastRestorePoint.Value;
            if (age.TotalHours <= FreshWithinHours)
            {
                freshness = RestorePointFreshness.Fresh;
                ageText = $"Point de restauration récent (il y a {Math.Floor(age.TotalHours)} h).";
            }
            else if (age.TotalDays <= AgingWithinDays)
            {
                freshness = RestorePointFreshness.Aging;
                ageText = $"Point de restauration d'il y a {Math.Floor(age.TotalDays)} j.";
            }
            else
            {
                freshness = RestorePointFreshness.Stale;
                ageText = $"Dernier point de restauration ancien (il y a {Math.Floor(age.TotalDays)} j).";
            }
        }

        var shouldCreate = aboutToApplyChanges && freshness != RestorePointFreshness.Fresh;

        string guidance;
        if (!aboutToApplyChanges)
            guidance = ageText;
        else if (shouldCreate)
            guidance = ageText + " Créez un point de restauration avant d'appliquer des changements (filet de " +
                       "sécurité système, réversible).";
        else
            guidance = ageText + " Filet de sécurité en place : inutile d'en créer un autre avant d'appliquer.";

        return new RestorePointAssessment(freshness, shouldCreate, guidance);
    }
}
