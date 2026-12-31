namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Nature du contenu audio diffusé (conditionne le débit utile).</summary>
public enum AudioContentType
{
    /// <summary>Voix seule (commentaire).</summary>
    VoiceOnly,
    /// <summary>Jeu + voix.</summary>
    GameAndVoice,
    /// <summary>Contenu à dominante musicale.</summary>
    MusicFocused
}

/// <summary>Adéquation du débit audio au contenu.</summary>
public enum AudioBitrateVerdict { TooLow, Good, Generous, Wasteful, Unknown }

/// <summary>Bilan de débit audio + conseil guidé.</summary>
public sealed record AudioBitrateAssessment(
    AudioBitrateVerdict Verdict,
    int Kbps,
    string Guidance);

/// <summary>
/// Conseille PUREMENT sur le DÉBIT AUDIO du flux (AAC, kbps) selon la nature du contenu — complément du
/// conseil de débit VIDÉO (<c>StreamingBitrateAdvisor</c>), spec fiches 72/74. Un contenu musical mérite
/// plus de débit qu'une voix seule, mais au-delà d'un seuil le gain devient inaudible en direct.
///
/// <para><b>Honnêteté (fiche 00) :</b> l'audio PARTAGE le débit montant avec la vidéo — chaque kbps donné
/// à l'audio est un kbps en moins pour l'image, et les plateformes plafonnent le débit TOTAL ; un débit
/// excessif n'améliore rien d'audible en streaming. Guidé (réglé dans OBS), l'application ne change rien ;
/// concerne la qualité SONORE du direct, jamais les FPS. Débit ≤ 0 → inconnu. Seuils documentés.</para>
/// </summary>
public static class StreamAudioBitrateAdvisor
{
    public static AudioBitrateAssessment Assess(int kbps, AudioContentType content)
    {
        if (kbps <= 0)
            return new AudioBitrateAssessment(AudioBitrateVerdict.Unknown, kbps,
                "Débit audio indisponible : impossible de conseiller.");

        (int tooLowBelow, int generousAt, int wastefulAt) = content switch
        {
            AudioContentType.MusicFocused => (128, 256, 384),
            AudioContentType.GameAndVoice => (96, 192, 320),
            _ => (64, 160, 256) // VoiceOnly
        };

        AudioBitrateVerdict verdict =
            kbps < tooLowBelow ? AudioBitrateVerdict.TooLow
            : kbps < generousAt ? AudioBitrateVerdict.Good
            : kbps < wastefulAt ? AudioBitrateVerdict.Generous
            : AudioBitrateVerdict.Wasteful;

        return new AudioBitrateAssessment(verdict, kbps,
            Guidance(verdict, kbps, Label(content), tooLowBelow, generousAt, wastefulAt));
    }

    private static string Label(AudioContentType c) => c switch
    {
        AudioContentType.MusicFocused => "un contenu musical",
        AudioContentType.GameAndVoice => "du jeu + voix",
        _ => "la voix seule"
    };

    private static string Guidance(AudioBitrateVerdict verdict, int kbps, string content, int floor, int generousAt, int wastefulAt) =>
        verdict switch
        {
            AudioBitrateVerdict.TooLow =>
                $"{kbps} kbps : bas pour {content}. Monter vers {floor}–{generousAt} kbps (AAC) améliore nettement " +
                "la clarté. L'audio partage le débit montant avec la vidéo.",
            AudioBitrateVerdict.Good =>
                $"{kbps} kbps : bon pour {content}. Bon équilibre son/vidéo ; l'audio partage le budget montant " +
                "avec l'image.",
            AudioBitrateVerdict.Generous =>
                $"{kbps} kbps : généreux pour {content} — audible surtout sur de la musique au casque ; au-delà, " +
                "le gain devient inaudible en direct et mord sur le débit vidéo.",
            _ =>
                $"{kbps} kbps : excessif pour {content}. Au-delà de ~{wastefulAt} kbps le gain est inaudible en " +
                "direct, et ce débit serait mieux employé par la vidéo. Redescendre."
        };
}
