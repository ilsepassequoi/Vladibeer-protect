namespace UltimatePcOptimizer.Core.Backup;

/// <summary>Résultat de la vérification d'une restauration, pour une sauvegarde.</summary>
public enum RestoreOutcome
{
    /// <summary>La valeur est bien revenue à l'état d'origine (ou a bien été supprimée si elle n'existait pas avant).</summary>
    Restored,

    /// <summary>La valeur est encore celle appliquée par l'optimisation : la restauration n'a pas pris.</summary>
    NotRestored,

    /// <summary>La valeur actuelle n'est ni l'origine ni l'appliquée : un tiers l'a modifiée.</summary>
    Unexpected,

    /// <summary>La valeur actuelle n'a pas pu être lue : vérification impossible.</summary>
    Unknown
}

/// <summary>Vérification d'une sauvegarde après restauration.</summary>
/// <param name="BackupKey">Clé de la sauvegarde.</param>
/// <param name="RuleId">Règle d'origine.</param>
/// <param name="PriorValue">Valeur d'origine attendue après restauration (null = devait ne pas exister).</param>
/// <param name="AppliedValue">Valeur qu'avait appliquée l'optimisation.</param>
/// <param name="CurrentValue">Valeur relue maintenant (null = absente/non lisible).</param>
/// <param name="Outcome">Verdict.</param>
public sealed record RestoreCheck(
    string BackupKey,
    string RuleId,
    string? PriorValue,
    string AppliedValue,
    string? CurrentValue,
    RestoreOutcome Outcome);

/// <summary>Bilan d'une vérification de restauration.</summary>
/// <param name="Checks">Un verdict par sauvegarde vérifiée.</param>
public sealed record RestoreVerification(IReadOnlyList<RestoreCheck> Checks)
{
    /// <summary>Nombre de valeurs bien restaurées.</summary>
    public int RestoredCount => Checks.Count(c => c.Outcome == RestoreOutcome.Restored);
    /// <summary>Nombre de valeurs encore à l'état appliqué.</summary>
    public int NotRestoredCount => Checks.Count(c => c.Outcome == RestoreOutcome.NotRestored);
    /// <summary>Nombre de valeurs inattendues (tierces).</summary>
    public int UnexpectedCount => Checks.Count(c => c.Outcome == RestoreOutcome.Unexpected);
    /// <summary>Nombre de valeurs non vérifiables.</summary>
    public int UnknownCount => Checks.Count(c => c.Outcome == RestoreOutcome.Unknown);

    /// <summary>Vrai si au moins une sauvegarde a été vérifiée et toutes sont restaurées.</summary>
    public bool AllRestored => Checks.Count > 0 && Checks.All(c => c.Outcome == RestoreOutcome.Restored);
}

/// <summary>
/// Vérifie <b>honnêtement</b> qu'une restauration a réellement remis les valeurs d'origine
/// (fiche 101). À la différence d'une comparaison d'instantanés générique, chaque sauvegarde connaît
/// à la fois la valeur d'origine (<see cref="BackupEntry.PriorValue"/>) et la valeur appliquée
/// (<see cref="BackupEntry.AppliedValue"/>), ce qui permet de distinguer « encore à l'état appliqué »
/// d'« une valeur tierce inattendue ».
///
/// <para>Logique pure et déterministe : elle ne lit ni n'écrit le système, elle compare les
/// sauvegardes aux valeurs relues fournies (indexées par <see cref="BackupEntry.BackupKey"/>). Une
/// valeur absente ou non lisible donne un verdict prudent (Restored seulement si l'origine devait ne
/// pas exister, sinon Unknown) plutôt qu'un faux positif.</para>
/// </summary>
public static class RestoreVerifier
{
    /// <summary>
    /// Vérifie les sauvegardes <paramref name="restored"/> contre les valeurs actuellement lues
    /// <paramref name="currentByBackupKey"/> (clé = <see cref="BackupEntry.BackupKey"/> ; valeur null = non lisible).
    /// </summary>
    public static RestoreVerification Verify(
        IEnumerable<BackupEntry> restored,
        IReadOnlyDictionary<string, string?> currentByBackupKey)
    {
        ArgumentNullException.ThrowIfNull(restored);
        ArgumentNullException.ThrowIfNull(currentByBackupKey);

        var checks = new List<RestoreCheck>();

        foreach (var b in restored)
        {
            bool present = currentByBackupKey.TryGetValue(b.BackupKey, out var current);
            bool readable = present && current is not null;

            RestoreOutcome outcome;
            if (b.PriorValue is null)
            {
                // L'origine n'existait pas : restauration = suppression.
                outcome =
                    !readable ? RestoreOutcome.Restored
                    : string.Equals(current, b.AppliedValue, StringComparison.Ordinal) ? RestoreOutcome.NotRestored
                    : RestoreOutcome.Unexpected;
            }
            else
            {
                outcome =
                    !readable ? RestoreOutcome.Unknown
                    : string.Equals(current, b.PriorValue, StringComparison.Ordinal) ? RestoreOutcome.Restored
                    : string.Equals(current, b.AppliedValue, StringComparison.Ordinal) ? RestoreOutcome.NotRestored
                    : RestoreOutcome.Unexpected;
            }

            checks.Add(new RestoreCheck(b.BackupKey, b.RuleId, b.PriorValue, b.AppliedValue, readable ? current : null, outcome));
        }

        return new RestoreVerification(checks);
    }
}
