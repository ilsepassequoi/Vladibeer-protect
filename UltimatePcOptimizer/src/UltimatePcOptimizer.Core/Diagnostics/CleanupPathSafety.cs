using System.Linq;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict de confinement d'un chemin à supprimer.</summary>
public enum CleanupPathVerdict
{
    /// <summary>Strictement à l'intérieur d'une racine autorisée : suppression permise.</summary>
    SafeToDelete,
    /// <summary>En dehors de toute racine autorisée.</summary>
    OutsideAllowedRoots,
    /// <summary>Le chemin EST une racine autorisée : on ne supprime jamais la racine elle-même.</summary>
    IsAProtectedRoot,
    /// <summary>Le chemin tente de remonter au-dessus de la racine du disque (« .. » en trop).</summary>
    EscapesViaTraversal,
    /// <summary>Chemin non absolu (ou forme non prise en charge, ex. UNC) : refusé par prudence.</summary>
    NotAbsolute
}

/// <summary>Décision de <see cref="CleanupPathSafety.Evaluate"/>. <see cref="IsSafe"/> doit être vrai avant toute suppression.</summary>
public sealed record CleanupPathDecision(CleanupPathVerdict Verdict, string? MatchedRoot, string Explanation)
{
    public bool IsSafe => Verdict == CleanupPathVerdict.SafeToDelete;
}

/// <summary>
/// Garde-fou PUR et sans I/O : décide si un chemin à supprimer est STRICTEMENT confiné dans l'une des
/// racines de nettoyage sanctionnées (ex. %TEMP%), avant que la couche Windows ne supprime quoi que ce
/// soit (spec fiche 29, principe de sûreté/moindre privilège fiche 00). C'est l'invariant dur « ne
/// jamais supprimer en dehors des dossiers temporaires prévus », complémentaire des exclusions choisies
/// par l'utilisateur et du filtre d'âge de <see cref="CleanupPlanner"/>.
///
/// <para>La normalisation est purement lexicale (aucun accès disque) : séparateurs unifiés, segments
/// « . » ignorés, « .. » résolus, comparaison insensible à la casse (sémantique Windows). Un « .. » qui
/// sortirait d'une racine autorisée tombe en <see cref="CleanupPathVerdict.OutsideAllowedRoots"/> ; un
/// « .. » qui remonterait au-dessus du disque est signalé explicitement. En cas de doute, on refuse.</para>
/// </summary>
public static class CleanupPathSafety
{
    public static CleanupPathDecision Evaluate(string candidatePath, IReadOnlyList<string> allowedRoots)
    {
        ArgumentNullException.ThrowIfNull(candidatePath);
        ArgumentNullException.ThrowIfNull(allowedRoots);

        if (!TryNormalize(candidatePath, out string prefix, out var segs, out bool escaped))
            return new CleanupPathDecision(CleanupPathVerdict.NotAbsolute,
                null, "Chemin non absolu ou de forme non prise en charge : refusé.");

        if (escaped)
            return new CleanupPathDecision(CleanupPathVerdict.EscapesViaTraversal,
                null, "Le chemin remonte au-dessus de la racine du disque (« .. » en trop) : refusé.");

        foreach (var root in allowedRoots)
        {
            if (!TryNormalize(root ?? "", out string rootPrefix, out var rootSegs, out bool rootEscaped) || rootEscaped)
                throw new ArgumentException($"Racine autorisée non absolue ou invalide : « {root} ».", nameof(allowedRoots));

            if (!string.Equals(prefix, rootPrefix, StringComparison.Ordinal))
                continue;

            if (SequenceEqual(segs, rootSegs))
                return new CleanupPathDecision(CleanupPathVerdict.IsAProtectedRoot,
                    root, "Ce chemin est une racine de nettoyage elle-même : jamais supprimée (seul son contenu l'est).");

            if (IsStrictPrefix(rootSegs, segs))
                return new CleanupPathDecision(CleanupPathVerdict.SafeToDelete,
                    root, "Chemin strictement à l'intérieur d'une racine de nettoyage autorisée.");
        }

        return new CleanupPathDecision(CleanupPathVerdict.OutsideAllowedRoots,
            null, "Chemin en dehors de toute racine de nettoyage autorisée : suppression refusée.");
    }

    // Normalisation lexicale. prefix = "c:" (disque) ou "/" (POSIX). Renvoie false si non absolu / UNC.
    private static bool TryNormalize(string path, out string prefix, out List<string> segs, out bool escaped)
    {
        prefix = "";
        segs = new List<string>();
        escaped = false;

        if (string.IsNullOrWhiteSpace(path)) return false;

        string p = path.Trim().Replace('\\', '/');
        string rest;

        if (p.StartsWith("//", StringComparison.Ordinal))
            return false; // UNC non pris en charge (suppression réseau hors périmètre)
        if (p.Length >= 2 && char.IsLetter(p[0]) && p[1] == ':')
        {
            prefix = p.Substring(0, 2).ToLowerInvariant(); // "c:"
            rest = p.Substring(2);
        }
        else if (p.StartsWith("/", StringComparison.Ordinal))
        {
            prefix = "/";
            rest = p;
        }
        else
        {
            return false; // relatif
        }

        foreach (var raw in rest.Split('/'))
        {
            if (raw.Length == 0 || raw == ".") continue;
            if (raw == "..")
            {
                if (segs.Count > 0) segs.RemoveAt(segs.Count - 1);
                else escaped = true;
                continue;
            }
            segs.Add(raw.ToLowerInvariant());
        }

        return true;
    }

    private static bool SequenceEqual(List<string> a, List<string> b)
        => a.Count == b.Count && a.SequenceEqual(b, StringComparer.Ordinal);

    // root est un préfixe STRICT de candidate (candidate est un descendant, pas la racine elle-même).
    private static bool IsStrictPrefix(List<string> root, List<string> candidate)
    {
        if (candidate.Count <= root.Count) return false;
        for (int i = 0; i < root.Count; i++)
            if (!string.Equals(root[i], candidate[i], StringComparison.Ordinal))
                return false;
        return true;
    }
}
