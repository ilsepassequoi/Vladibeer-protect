using System.Linq;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Résultat de confiance d'une signature, tel que rapporté par Windows (WinVerifyTrust).</summary>
public enum SignatureVerdict
{
    /// <summary>Signature présente et jugée valide par le système (chaîne de certificats de confiance).</summary>
    Valid,
    /// <summary>Signature présente mais invalide (altérée, certificat non fiable, expiré, révoqué…).</summary>
    Invalid,
    /// <summary>Paquet non signé.</summary>
    Unsigned
}

/// <summary>Raison d'un refus par <see cref="SignatureAcceptancePolicy"/>.</summary>
public enum SignatureRejectionReason
{
    /// <summary>Le paquet n'est pas signé.</summary>
    Unsigned,
    /// <summary>La signature n'est pas de confiance selon le système.</summary>
    NotTrusted,
    /// <summary>Signature valide mais signataire inattendu (le sujet ne correspond pas).</summary>
    WrongPublisher,
    /// <summary>Signature valide mais certificat inattendu (empreinte hors liste épinglée).</summary>
    UnexpectedCertificate
}

/// <summary>Identité du signataire telle que relevée par Windows (les champs inconnus sont nuls).</summary>
public sealed record SignerIdentity(SignatureVerdict Verdict, string? Subject, string? Thumbprint);

/// <summary>Publisher attendu : un sujet exact (facultatif) et/ou des empreintes de certificat épinglées.</summary>
public sealed record ExpectedPublisher(string? ExpectedSubject, IReadOnlyList<string> AllowedThumbprints);

/// <summary>Décision de <see cref="SignatureAcceptancePolicy.Evaluate"/>.</summary>
public sealed record SignatureAcceptance(bool Accepted, SignatureRejectionReason? Reason, string Summary);

/// <summary>
/// Décide PUREMENT si une signature Authenticode relevée est acceptable pour une mise à jour
/// (spec fiche 17, maillon « vérification de la signature » de la chaîne de confiance). C'est une
/// défense en profondeur qui s'ajoute à la vérification d'intégrité SHA-256
/// (<see cref="UpdateIntegrityVerifier"/>) : une signature système « valide » ne suffit pas, il faut
/// que le signataire soit CELUI attendu (sujet épinglé et/ou empreinte de certificat épinglée) — sinon
/// n'importe quel binaire signé par un éditeur de confiance quelconque passerait.
///
/// <para><b>Honnêteté (fiche 00) :</b> cette classe ne fait que <i>décider</i> à partir de faits déjà
/// relevés. L'appel réel à WinVerifyTrust et l'extraction du sujet / de l'empreinte du certificat sont
/// des étapes Windows et restent 🔲. Un refus DOIT bloquer l'installation ; en cas de doute, on refuse.</para>
/// </summary>
public static class SignatureAcceptancePolicy
{
    public static SignatureAcceptance Evaluate(SignerIdentity signer, ExpectedPublisher policy)
    {
        ArgumentNullException.ThrowIfNull(signer);
        ArgumentNullException.ThrowIfNull(policy);

        bool hasSubject = !string.IsNullOrWhiteSpace(policy.ExpectedSubject);
        var allowed = (policy.AllowedThumbprints ?? Array.Empty<string>())
            .Select(NormalizeThumbprint)
            .Where(t => t.Length > 0)
            .ToHashSet();

        // Une politique d'épinglage DOIT épingler quelque chose, sinon elle ne protège de rien.
        if (!hasSubject && allowed.Count == 0)
            throw new ArgumentException(
                "Politique de signature vide : un sujet attendu et/ou une empreinte épinglée est requis.",
                nameof(policy));

        switch (signer.Verdict)
        {
            case SignatureVerdict.Unsigned:
                return Reject(SignatureRejectionReason.Unsigned,
                    "Paquet non signé : installation refusée.");
            case SignatureVerdict.Invalid:
                return Reject(SignatureRejectionReason.NotTrusted,
                    "Signature non valide ou non fiable (altérée, expirée ou révoquée) : installation refusée.");
        }

        // À partir d'ici, la signature est jugée valide par le système.
        if (hasSubject)
        {
            string expected = policy.ExpectedSubject!.Trim();
            if (string.IsNullOrWhiteSpace(signer.Subject) ||
                !string.Equals(signer.Subject.Trim(), expected, StringComparison.OrdinalIgnoreCase))
            {
                return Reject(SignatureRejectionReason.WrongPublisher,
                    "Signature valide mais signataire inattendu : le sujet du certificat ne correspond pas à " +
                    "l'éditeur attendu. Installation refusée.");
            }
        }

        if (allowed.Count > 0)
        {
            string thumb = NormalizeThumbprint(signer.Thumbprint);
            if (thumb.Length == 0 || !allowed.Contains(thumb))
            {
                return Reject(SignatureRejectionReason.UnexpectedCertificate,
                    "Signature valide mais certificat inattendu : son empreinte n'est pas dans la liste " +
                    "épinglée. Installation refusée.");
            }
        }

        return new SignatureAcceptance(true, null,
            "Signature valide et signataire conforme à l'éditeur attendu : contrôle de signature franchi " +
            "(l'intégrité SHA-256 reste vérifiée séparément).");
    }

    private static SignatureAcceptance Reject(SignatureRejectionReason reason, string summary) =>
        new(false, reason, summary);

    /// <summary>Normalise une empreinte : ne garde que les chiffres hexadécimaux, en majuscules.</summary>
    internal static string NormalizeThumbprint(string? raw)
    {
        if (string.IsNullOrEmpty(raw)) return string.Empty;
        return new string(raw.Where(Uri.IsHexDigit).ToArray()).ToUpperInvariant();
    }
}
