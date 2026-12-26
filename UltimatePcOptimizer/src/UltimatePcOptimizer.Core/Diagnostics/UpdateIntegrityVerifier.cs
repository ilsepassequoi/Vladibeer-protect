using System.Security.Cryptography;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Issue d'une vérification d'intégrité SHA-256.</summary>
public enum IntegrityStatus
{
    /// <summary>L'empreinte calculée correspond à l'empreinte attendue.</summary>
    Match,

    /// <summary>L'empreinte calculée diffère : le fichier est altéré ou corrompu.</summary>
    Mismatch,

    /// <summary>L'empreinte attendue est invalide (longueur ou caractères incorrects).</summary>
    InvalidExpectedHash
}

/// <summary>
/// Vérificateur d'intégrité SHA-256 (spec fiche 17, chaîne de confiance). À partir du contenu
/// téléchargé et de l'empreinte attendue publiée dans le manifeste de version, il calcule le
/// SHA-256 et le compare à l'attendu en temps constant. C'est le morceau réutilisable que
/// l'installeur côté Windows appellera avant d'installer quoi que ce soit.
///
/// <para>Honnête (fiche 00) : ceci vérifie l'<b>intégrité</b> (le fichier n'a pas été modifié ni
/// corrompu depuis sa publication), <b>pas</b> l'<b>authenticité</b> de l'éditeur — la vérification
/// de signature Authenticode reste côté Windows et est marquée 🔲. Un échec doit bloquer
/// l'installation : on ne propose jamais d'installer un paquet dont l'empreinte ne correspond pas.
/// Logique pure et testée ; le téléchargement du paquet se fait ailleurs.</para>
/// </summary>
public static class UpdateIntegrityVerifier
{
    /// <summary>Nombre d'octets d'une empreinte SHA-256 (32 octets = 64 caractères hexadécimaux).</summary>
    public const int Sha256ByteLength = 32;

    /// <summary>Vérifie l'intégrité d'un contenu en mémoire contre <paramref name="expectedHex"/>.</summary>
    public static IntegrityResult Verify(byte[] content, string expectedHex)
    {
        if (content is null) throw new ArgumentNullException(nameof(content));
        using var sha = SHA256.Create();
        return Compare(sha.ComputeHash(content), expectedHex);
    }

    /// <summary>Vérifie l'intégrité d'un flux (lu en entier) contre <paramref name="expectedHex"/>.</summary>
    public static IntegrityResult Verify(Stream content, string expectedHex)
    {
        if (content is null) throw new ArgumentNullException(nameof(content));
        using var sha = SHA256.Create();
        return Compare(sha.ComputeHash(content), expectedHex);
    }

    /// <summary>
    /// Indique si <paramref name="hex"/> est une empreinte SHA-256 valide (64 caractères
    /// hexadécimaux, après normalisation : espaces retirés, préfixe « sha256: » toléré, casse ignorée).
    /// </summary>
    public static bool IsValidSha256Hex(string? hex) => TryParseExpected(hex, out _, out _);

    /// <summary>Calcule le SHA-256 d'un flux et le renvoie en hexadécimal minuscule.</summary>
    public static string ComputeSha256Hex(Stream content)
    {
        if (content is null) throw new ArgumentNullException(nameof(content));
        using var sha = SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(content)).ToLowerInvariant();
    }

    private static IntegrityResult Compare(byte[] computed, string? expectedHex)
    {
        string computedHex = Convert.ToHexString(computed).ToLowerInvariant();

        if (!TryParseExpected(expectedHex, out var expectedBytes, out var expectedNormalized))
            return new IntegrityResult(IntegrityStatus.InvalidExpectedHash, computedHex, expectedNormalized);

        bool match = CryptographicOperations.FixedTimeEquals(computed, expectedBytes);
        return new IntegrityResult(
            match ? IntegrityStatus.Match : IntegrityStatus.Mismatch,
            computedHex,
            expectedNormalized);
    }

    /// <summary>
    /// Normalise l'empreinte attendue (espaces retirés, préfixe "sha256:" toléré, minuscule) et la
    /// convertit en octets. Renvoie faux si elle n'est pas 64 caractères hexadécimaux valides.
    /// </summary>
    private static bool TryParseExpected(string? expectedHex, out byte[] bytes, out string normalized)
    {
        bytes = Array.Empty<byte>();
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(expectedHex)) return false;

        var cleaned = expectedHex.Trim();
        if (cleaned.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
            cleaned = cleaned["sha256:".Length..];
        cleaned = cleaned.Replace(" ", "").Replace("\t", "").Replace("-", "").ToLowerInvariant();

        normalized = cleaned;
        if (cleaned.Length != Sha256ByteLength * 2) return false;

        var parsed = new byte[Sha256ByteLength];
        for (int i = 0; i < Sha256ByteLength; i++)
        {
            int hi = HexValue(cleaned[i * 2]);
            int lo = HexValue(cleaned[i * 2 + 1]);
            if (hi < 0 || lo < 0) return false;
            parsed[i] = (byte)((hi << 4) | lo);
        }

        bytes = parsed;
        return true;
    }

    private static int HexValue(char c) => c switch
    {
        >= '0' and <= '9' => c - '0',
        >= 'a' and <= 'f' => c - 'a' + 10,
        _ => -1
    };
}

/// <summary>Résultat de <see cref="UpdateIntegrityVerifier"/>.</summary>
/// <param name="Status">Match / Mismatch / InvalidExpectedHash.</param>
/// <param name="ComputedSha256">L'empreinte calculée du contenu, en hexadécimal minuscule.</param>
/// <param name="ExpectedSha256">L'empreinte attendue normalisée (ou ce qui a pu l'être).</param>
public sealed record IntegrityResult(
    IntegrityStatus Status,
    string ComputedSha256,
    string ExpectedSha256)
{
    /// <summary>Vrai seulement si l'intégrité est confirmée.</summary>
    public bool IsVerified => Status == IntegrityStatus.Match;
}
