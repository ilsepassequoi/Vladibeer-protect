namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Streaming platform whose ingest limit shapes the advised bitrate.</summary>
public enum StreamingPlatform { Twitch, YouTube, Generic }

/// <summary>
/// Advises an H.264 streaming video bitrate from the output resolution and frame rate,
/// capped to the target platform's ingest limit (spec fiches 72/74, streaming settings
/// guidance). Pure, deterministic and unit-tested; it is a <b>calculator</b> for the
/// Streaming page (the user picks platform and output resolution), never an automatic
/// change — the bitrate is set in OBS. The baseline numbers follow commonly published
/// H.264 streaming recommendations and are indicative, not a quality guarantee.
/// </summary>
public static class StreamingBitrateAdvisor
{
    // Documented, conservative platform ingest ceilings (kbps).
    /// <summary>Practical Twitch ceiling for most (non-partner) streamers.</summary>
    public const int TwitchMaxKbps = 6000;
    /// <summary>YouTube's published maximum (~4K60 H.264).</summary>
    public const int YouTubeMaxKbps = 51000;
    /// <summary>A neutral ceiling for an unspecified RTMP target.</summary>
    public const int GenericMaxKbps = 10000;

    public static int PlatformMax(StreamingPlatform platform) => platform switch
    {
        StreamingPlatform.Twitch => TwitchMaxKbps,
        StreamingPlatform.YouTube => YouTubeMaxKbps,
        _ => GenericMaxKbps,
    };

    /// <summary>
    /// Baseline video bitrate (kbps) before platform capping, from output height in pixels
    /// and frame rate. 50 fps and above is treated as "high frame rate".
    /// </summary>
    public static int BaselineKbps(int heightPx, int fps)
    {
        bool high = fps >= 50;
        return heightPx switch
        {
            >= 2160 => high ? 40000 : 30000, // 2160p (4K)
            >= 1440 => high ? 18000 : 13000, // 1440p
            >= 1080 => high ? 9000 : 6000,   // 1080p
            >= 720 => high ? 4500 : 3500,    // 720p
            _ => 2500,                       // 480p and below
        };
    }

    /// <summary>Advises a bitrate for the given output, capped to the platform's ceiling.</summary>
    public static BitrateAdvice Advise(int heightPx, int fps, StreamingPlatform platform)
    {
        int baseline = BaselineKbps(heightPx, fps);
        int max = PlatformMax(platform);
        bool capped = baseline > max;
        int suggested = capped ? max : baseline;

        string note = capped
            ? $"Débit plafonné à {max} kbps par la plateforme : pour garder de la qualité, baissez la " +
              "résolution ou les FPS de sortie plutôt que de dépasser ce plafond."
            : "Débit indicatif d'après des recommandations publiques H.264 ; ajustez-le selon votre débit " +
              "montant réel (gardez une marge).";

        return new BitrateAdvice(suggested, max, capped, note);
    }
}

/// <summary>
/// A streaming bitrate suggestion. <see cref="SuggestedKbps"/> never exceeds
/// <see cref="PlatformMaxKbps"/>; <see cref="CappedByPlatform"/> says whether the platform
/// ceiling was the limiting factor. <see cref="Note"/> is a ready-to-show, honest sentence.
/// </summary>
public sealed record BitrateAdvice(
    int SuggestedKbps,
    int PlatformMaxKbps,
    bool CappedByPlatform,
    string Note);
