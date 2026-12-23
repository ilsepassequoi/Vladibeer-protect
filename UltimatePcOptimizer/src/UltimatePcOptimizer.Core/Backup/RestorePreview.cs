namespace UltimatePcOptimizer.Core.Backup;

/// <summary>Effet prévu d'une opération de restauration sur l'état actuel.</summary>
public enum RestorePreviewEffect
{
    /// <summary>Réécriture : la valeur actuelle diffère de l'origine, elle sera remise.</summary>
    WillSet,
    /// <summary>Aucun changement : la valeur actuelle est déjà l'origine.</summary>
    AlreadyAtOriginal,
    /// <summary>Suppression : une valeur existe, l'origine était « absente », elle sera retirée.</summary>
    WillDelete,
    /// <summary>État actuel non fourni ou non lisible : l'effet ne peut pas être prévu précisément.</summary>
    CurrentUnknown
}

/// <summary>Ligne de prévisualisation : ce qu'une opération de restauration ferait, vu l'état actuel.</summary>
public sealed record RestorePreviewItem(
    string BackupKey,
    string OriginRuleId,
    RestoreOperationKind Kind,
    string? TargetValue,
    string? CurrentValue,
    RestorePreviewEffect Effect);

/// <summary>
/// Bilan d'une prévisualisation. <see cref="WillChangeCount"/> = réécritures + suppressions,
/// <see cref="NoOpCount"/> = déjà à l'origine, <see cref="UnknownCount"/> = état actuel inconnu.
/// La somme des trois vaut toujours le nombre de lignes.
/// </summary>
public sealed record RestorePreviewSummary(
    IReadOnlyList<RestorePreviewItem> Items,
    int WillChangeCount,
    int NoOpCount,
    int UnknownCount)
{
    /// <summary>Vrai si au moins une clé serait réellement modifiée.</summary>
    public bool AnyChange => WillChangeCount > 0;
}

/// <summary>
/// Calcule PUREMENT ce qu'une restauration ferait, AVANT de l'appliquer, en confrontant un
/// <see cref="RestorePlan"/> à l'état actuel relevé (spec fiches 69/101). Là où
/// <see cref="RestoreVerifier"/> confirme APRÈS coup qu'une restauration a bien eu lieu, ceci répond
/// à la question posée AVANT que l'utilisateur ne confirme : « qu'est-ce qui va changer si je
/// restaure ? » — pour ne jamais présenter une restauration comme ayant un effet qu'elle n'a pas.
///
/// <para>Contrat d'état actuel identique à <see cref="RestoreVerifier"/> : dictionnaire indexé par
/// <see cref="BackupEntry.BackupKey"/>, une valeur nulle ou une clé absente valant « non lisible /
/// inconnu ». <b>Honnêteté (fiche 00) :</b> pour une suppression (l'origine n'existait pas), le modèle
/// ne distingue pas « déjà absent » de « non lisible » ; dans le doute l'effet est
/// <see cref="RestorePreviewEffect.CurrentUnknown"/> plutôt qu'un faux « rien à faire ». Rien n'est
/// écrit : l'écriture réelle puis la vérification restent des étapes Windows 🔲.</para>
/// </summary>
public static class RestorePreview
{
    public static RestorePreviewSummary Build(
        RestorePlan plan,
        IReadOnlyDictionary<string, string?> currentByBackupKey)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(currentByBackupKey);

        var items = new List<RestorePreviewItem>();
        int willChange = 0, noOp = 0, unknown = 0;

        foreach (var op in plan.Operations)
        {
            bool present = currentByBackupKey.TryGetValue(op.BackupKey, out var current);
            bool readable = present && current is not null;

            RestorePreviewEffect effect;
            if (!readable)
            {
                effect = RestorePreviewEffect.CurrentUnknown;
                unknown++;
            }
            else if (op.Kind == RestoreOperationKind.SetValue)
            {
                if (string.Equals(current, op.ValueToRestore, StringComparison.Ordinal))
                {
                    effect = RestorePreviewEffect.AlreadyAtOriginal;
                    noOp++;
                }
                else
                {
                    effect = RestorePreviewEffect.WillSet;
                    willChange++;
                }
            }
            else // DeleteValue : une valeur lisible existe, l'origine était absente → suppression
            {
                effect = RestorePreviewEffect.WillDelete;
                willChange++;
            }

            items.Add(new RestorePreviewItem(
                op.BackupKey, op.OriginRuleId, op.Kind, op.ValueToRestore,
                readable ? current : null, effect));
        }

        return new RestorePreviewSummary(items, willChange, noOp, unknown);
    }
}
