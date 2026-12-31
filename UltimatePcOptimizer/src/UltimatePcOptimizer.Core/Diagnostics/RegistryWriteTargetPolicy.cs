using System.Linq;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict d'autorisation d'écriture sur une cible du registre.</summary>
public enum RegistryWriteVerdict
{
    /// <summary>Cible à l'intérieur (ou égale) d'une clé sanctionnée : écriture permise.</summary>
    SafeToWrite,
    /// <summary>En dehors de toute clé sanctionnée.</summary>
    OutsideAllowedKeys,
    /// <summary>Ruche inconnue (ni HKLM/HKCU/HKCR/HKU/HKCC) : refusée.</summary>
    UnknownHive,
    /// <summary>Cible vide, réduite à une ruche seule, ou mal formée.</summary>
    Malformed
}

/// <summary>Décision de <see cref="RegistryWriteTargetPolicy.Evaluate"/>. <see cref="IsSafe"/> doit être vrai avant toute écriture.</summary>
public sealed record RegistryWriteDecision(RegistryWriteVerdict Verdict, string? MatchedPrefix, string Explanation)
{
    public bool IsSafe => Verdict == RegistryWriteVerdict.SafeToWrite;
}

/// <summary>
/// Garde-fou PUR et sans I/O : décide si une écriture du registre vise une clé SANCTIONNÉE, avant que la
/// couche Windows (ou l'assistant élevé) n'écrive quoi que ce soit (spec fiches 09/10, moindre privilège
/// et sûreté fiche 00). Pendant d'<see cref="CleanupPathSafety"/>, côté registre : la cible d'un
/// <c>PlannedChange</c>/<c>ElevatedChangeRequest</c> est une chaîne qui a pu transiter par un lot
/// sérialisé — un bug ou une falsification ne doit jamais aboutir à écrire hors des sous-arbres que les
/// règles touchent légitimement.
///
/// <para>Normalisation registre (aucun accès disque) : alias de ruche (HKLM ↔ HKEY_LOCAL_MACHINE, etc.)
/// ramenés à une forme courte, séparateurs « \ » et « / » unifiés, comparaison insensible à la casse. Une
/// cible ÉGALE à une clé autorisée est permise (y écrire une valeur est légitime), tout comme un
/// descendant ; une ruche seule, ou toute cible hors des préfixes, est refusée. En cas de doute, on refuse.</para>
///
/// <para>Convention de nom de valeur : certaines cibles utilisent « clé|nom_de_valeur » quand le nom de
/// valeur contient lui-même des « \ » (ex. un chemin d'exécutable dans AppCompatFlags\Layers). Le
/// confinement ne porte alors que sur la CLÉ, à gauche du premier « | » ; le nom de valeur, à droite,
/// n'est pas soumis au confinement de clé.</para>
/// </summary>
public static class RegistryWriteTargetPolicy
{
    public static RegistryWriteDecision Evaluate(string target, IReadOnlyList<string> allowedKeyPrefixes)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(allowedKeyPrefixes);

        if (!TryNormalize(target, out string hive, out var segs))
            return new RegistryWriteDecision(RegistryWriteVerdict.UnknownHive,
                null, "Ruche de registre inconnue ou cible vide : écriture refusée.");
        if (segs.Count == 0)
            return new RegistryWriteDecision(RegistryWriteVerdict.Malformed,
                null, "Cible réduite à une ruche seule (aucune sous-clé) : écriture refusée.");

        foreach (var prefix in allowedKeyPrefixes)
        {
            if (!TryNormalize(prefix ?? "", out string pHive, out var pSegs) || pSegs.Count == 0)
                throw new ArgumentException(
                    $"Préfixe autorisé invalide (ruche inconnue ou sans sous-clé) : « {prefix} ».", nameof(allowedKeyPrefixes));

            if (!string.Equals(hive, pHive, StringComparison.Ordinal))
                continue;

            if (IsPrefixOrEqual(pSegs, segs))
                return new RegistryWriteDecision(RegistryWriteVerdict.SafeToWrite,
                    prefix, "Cible à l'intérieur (ou égale) d'une clé de registre sanctionnée.");
        }

        return new RegistryWriteDecision(RegistryWriteVerdict.OutsideAllowedKeys,
            null, "Cible hors de toute clé de registre sanctionnée : écriture refusée.");
    }

    private static bool TryNormalize(string target, out string hive, out List<string> segs)
    {
        hive = "";
        segs = new List<string>();
        if (string.IsNullOrWhiteSpace(target)) return false;

        // Convention « clé|nom_de_valeur » : on ne confine que la clé (à gauche du premier « | »).
        string keyPart = target.Trim();
        int bar = keyPart.IndexOf('|');
        if (bar >= 0) keyPart = keyPart.Substring(0, bar);

        var parts = keyPart.Replace('/', '\\').Split('\\');
        var nonEmpty = parts.Where(s => s.Length > 0).ToList();
        if (nonEmpty.Count == 0) return false;

        hive = CanonicalHive(nonEmpty[0]);
        if (hive.Length == 0) return false;

        for (int i = 1; i < nonEmpty.Count; i++)
            segs.Add(nonEmpty[i].ToLowerInvariant());
        return true;
    }

    private static string CanonicalHive(string h) => h.ToUpperInvariant() switch
    {
        "HKLM" or "HKEY_LOCAL_MACHINE" => "HKLM",
        "HKCU" or "HKEY_CURRENT_USER" => "HKCU",
        "HKCR" or "HKEY_CLASSES_ROOT" => "HKCR",
        "HKU" or "HKEY_USERS" => "HKU",
        "HKCC" or "HKEY_CURRENT_CONFIG" => "HKCC",
        _ => ""
    };

    private static bool IsPrefixOrEqual(List<string> prefix, List<string> target)
    {
        if (target.Count < prefix.Count) return false;
        for (int i = 0; i < prefix.Count; i++)
            if (!string.Equals(prefix[i], target[i], StringComparison.Ordinal))
                return false;
        return true;
    }
}
