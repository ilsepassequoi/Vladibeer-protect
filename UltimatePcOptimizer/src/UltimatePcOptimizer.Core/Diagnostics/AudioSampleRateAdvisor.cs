using System;
using System.Collections.Generic;
using System.Linq;
using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Rôle d'un point de terminaison audio dans la chaîne (lecture vs capture).</summary>
public enum AudioEndpointRole
{
    /// <summary>Sortie : casque ou haut-parleurs.</summary>
    Output,
    /// <summary>Entrée micro.</summary>
    CaptureMicrophone,
    /// <summary>Capture du son du bureau (stéréo mix / périphérique virtuel), utilisée en streaming.</summary>
    CaptureDesktop
}

/// <summary>
/// Format partagé Windows d'un point de terminaison audio, tel que lu dans « Format par défaut »
/// (Panneau Son → périphérique → Avancé). <paramref name="SampleRateHz"/> ≤ 0 = fréquence non lisible.
/// </summary>
public sealed record AudioEndpointFormat(string Name, AudioEndpointRole Role, int SampleRateHz);

/// <summary>Verdict sur la cohérence des fréquences d'échantillonnage de la chaîne audio.</summary>
public enum SampleRateVerdict
{
    /// <summary>Aucun format lisible : rien à comparer.</summary>
    Unknown,
    /// <summary>Un seul périphérique connu : aucune divergence possible.</summary>
    SingleEndpoint,
    /// <summary>Plusieurs périphériques, tous à la même fréquence : chaîne cohérente.</summary>
    Consistent,
    /// <summary>Fréquences divergentes : rééchantillonnage, alignement recommandé.</summary>
    AlignRecommended
}

/// <summary>Bilan de cohérence des fréquences d'échantillonnage + conseil guidé.</summary>
public sealed record SampleRateAdvice(
    SampleRateVerdict Verdict,
    IReadOnlyList<int> DistinctRatesHz,
    int? SuggestedRateHz,
    string Advice);

/// <summary>
/// Conseille PUREMENT sur la cohérence des fréquences d'échantillonnage des périphériques audio
/// (format partagé « Format par défaut » du Panneau Son), selon le scénario d'usage (spec fiches 73/74,
/// audio). Quand plusieurs périphériques tournent à des fréquences différentes, Windows doit
/// rééchantillonner à la volée ; côté capture, plusieurs sources à des fréquences divergentes qui
/// alimentent un même encodeur (OBS) peuvent produire des crachotements ou une désynchronisation.
/// Aligner les périphériques sur une fréquence commune — 48 kHz est le standard vidéo et le défaut d'OBS —
/// supprime ce rééchantillonnage.
///
/// <para><b>Honnêteté (fiche 00) :</b> c'est une affaire de QUALITÉ et de COHÉRENCE audio, pas de
/// performance — aucune promesse de FPS n'est faite (cela concerne le son, pas l'image). Si tous les
/// périphériques partagent déjà une même fréquence, l'advisor ne réclame PAS de passer à 48 kHz : la
/// cohérence prime, et forcer un changement neutre serait un placebo (tout au plus une note facultative
/// pour l'encodeur en streaming). L'application ne modifie aucun réglage : elle oriente, de façon guidée
/// et réversible, vers le Panneau Son. Lecture seule : un périphérique dont le format n'est pas lisible
/// (fréquence ≤ 0) est ignoré, jamais deviné.</para>
/// </summary>
public static class AudioSampleRateAdvisor
{
    /// <summary>Fréquence standard de la vidéo et défaut d'OBS.</summary>
    public const int VideoStandardHz = 48_000;

    private const string Guidance =
        " Réglage guidé : Panneau de configuration Son → périphérique → Propriétés → Avancé → " +
        "« Format par défaut ». L'application ne modifie rien. Aucune promesse de FPS.";

    public static SampleRateAdvice Advise(IReadOnlyList<AudioEndpointFormat>? endpoints, UsageScenario scenario)
    {
        var known = (endpoints ?? Array.Empty<AudioEndpointFormat>())
            .Where(e => e is not null && e.SampleRateHz > 0)
            .ToList();

        bool needsRecording = scenario is UsageScenario.Streaming or UsageScenario.Mixed;

        if (known.Count == 0)
        {
            return new SampleRateAdvice(SampleRateVerdict.Unknown, Array.Empty<int>(), null,
                "Aucun format audio lisible : impossible de comparer les fréquences d'échantillonnage. " +
                "Rien à conseiller tant que les périphériques audio ne sont pas détectés. Aucune promesse de FPS.");
        }

        var distinct = known.Select(e => e.SampleRateHz).Distinct().OrderBy(hz => hz).ToList();

        if (known.Count == 1)
        {
            int rate = distinct[0];
            string note = "Un seul périphérique audio connu (" + Khz(rate) + ") : aucune divergence " +
                          "possible, donc rien à corriger côté cohérence.";
            int? suggested = null;
            if (needsRecording && rate != VideoStandardHz)
            {
                suggested = VideoStandardHz;
                note += " Pour l'enregistrement/streaming, 48 kHz est le standard vidéo et le défaut d'OBS ; " +
                        "aligner ce périphérique sur 48 kHz évite un rééchantillonnage à l'encodage. Facultatif — " +
                        "c'est une question de qualité et de cohérence, pas de performance.";
            }
            else
            {
                note += " Aucune action requise.";
            }
            return new SampleRateAdvice(SampleRateVerdict.SingleEndpoint, distinct, suggested, note + Guidance);
        }

        if (distinct.Count == 1)
        {
            int rate = distinct[0];
            string note = "Tous les périphériques audio connus partagent la même fréquence (" + Khz(rate) +
                          ") : la chaîne est cohérente, aucun rééchantillonnage inutile entre eux.";
            int? suggested = null;
            if (needsRecording && rate != VideoStandardHz)
            {
                suggested = VideoStandardHz;
                note += " Pour le streaming, l'encodeur (OBS) travaille à 48 kHz par défaut ; passer l'ensemble " +
                        "à 48 kHz éviterait un rééchantillonnage à l'encodage. Facultatif, et uniquement par " +
                        "cohérence avec l'encodeur — pas un gain de performance.";
            }
            else
            {
                note += " Rien à changer.";
            }
            return new SampleRateAdvice(SampleRateVerdict.Consistent, distinct, suggested, note + Guidance);
        }

        string rates = string.Join(" / ", distinct.Select(Khz));
        string body = "Les périphériques audio n'ont pas la même fréquence d'échantillonnage (" + rates + ") : " +
                      "Windows doit rééchantillonner, ce qui peut introduire des crachotements ou une " +
                      "désynchronisation, surtout quand plusieurs sources audio alimentent un même encodeur.";
        body += needsRecording
            ? " Pour le streaming, alignez les périphériques sur 48 kHz (standard vidéo, défaut d'OBS) pour une " +
              "chaîne audio cohérente de bout en bout."
            : " Aligner les périphériques sur une même fréquence (48 kHz recommandé) supprime ce " +
              "rééchantillonnage. L'effet relève de la qualité et de la cohérence audio — pas de la performance.";

        return new SampleRateAdvice(SampleRateVerdict.AlignRecommended, distinct, VideoStandardHz, body + Guidance);
    }

    /// <summary>Formate une fréquence en kHz avec virgule décimale française (44100 → « 44,1 kHz »).</summary>
    private static string Khz(int hz)
    {
        int whole = hz / 1000;
        int tenths = (hz % 1000) / 100;
        return tenths == 0 ? whole + " kHz" : whole + "," + tenths + " kHz";
    }
}
