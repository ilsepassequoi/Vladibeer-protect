using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Un problème relevé sur un manifeste de version.</summary>
public enum ManifestProblem
{
    /// <summary>La version minimale supportée est supérieure à la dernière version : incohérent.</summary>
    MinGreaterThanLatest,

    /// <summary>L'URL de téléchargement est absente.</summary>
    DownloadUrlMissing,

    /// <summary>L'URL de téléchargement n'est pas une URL absolue.</summary>
    DownloadUrlNotAbsolute,

    /// <summary>L'URL de téléchargement n'est pas en HTTPS.</summary>
    DownloadUrlNotHttps,

    /// <summary>L'empreinte SHA-256 attendue est absente ou mal formée.</summary>
    InvalidSha256
}

/// <summary>
/// Valide un manifeste de version <b>avant</b> de lui faire confiance (spec fiche 17, chaîne de
/// confiance). C'est l'étape qui précède la décision de mise à jour (<see cref="UpdateChecker"/>)
/// et la vérification d'intégrité (<see cref="UpdateIntegrityVerifier"/>) : un manifeste incohérent
/// ou mal formé ne doit jamais déclencher de téléchargement.
///
/// <para>Contrôles : la version minimale supportée ne dépasse pas la dernière ; l'URL de
/// téléchargement est absolue et en <b>HTTPS</b> (refus du HTTP en clair) ; l'empreinte SHA-256 est
/// bien formée (64 hexadécimaux). Logique pure et testée — elle ne récupère rien sur le réseau.</para>
/// </summary>
public static class ReleaseManifestValidator
{
    /// <summary>Valide <paramref name="manifest"/> et renvoie la liste des problèmes éventuels.</summary>
    public static ManifestValidation Validate(ReleaseManifest manifest)
    {
        if (manifest is null) throw new ArgumentNullException(nameof(manifest));

        var problems = new List<ManifestProblem>();

        if (manifest.MinimumSupportedVersion > manifest.LatestVersion)
            problems.Add(ManifestProblem.MinGreaterThanLatest);

        // Une seule remarque d'URL (la première qui s'applique) pour rester lisible.
        if (string.IsNullOrWhiteSpace(manifest.DownloadUrl))
            problems.Add(ManifestProblem.DownloadUrlMissing);
        else if (!Uri.TryCreate(manifest.DownloadUrl.Trim(), UriKind.Absolute, out var uri))
            problems.Add(ManifestProblem.DownloadUrlNotAbsolute);
        else if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            problems.Add(ManifestProblem.DownloadUrlNotHttps);

        if (!UpdateIntegrityVerifier.IsValidSha256Hex(manifest.Sha256))
            problems.Add(ManifestProblem.InvalidSha256);

        return new ManifestValidation(problems.Count == 0, problems);
    }
}

/// <summary>Résultat de <see cref="ReleaseManifestValidator.Validate"/>.</summary>
/// <param name="IsValid">Vrai seulement si aucun problème n'a été relevé.</param>
/// <param name="Problems">Les problèmes relevés (vide si le manifeste est valide).</param>
public sealed record ManifestValidation(bool IsValid, IReadOnlyList<ManifestProblem> Problems);
