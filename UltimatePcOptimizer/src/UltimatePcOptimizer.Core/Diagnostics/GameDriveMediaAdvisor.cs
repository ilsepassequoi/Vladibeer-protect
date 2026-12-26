namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Classe de support du disque qui héberge les jeux.</summary>
public enum DriveMediaClass
{
    /// <summary>SSD NVMe (ou mémoire de classe stockage).</summary>
    Nvme,
    /// <summary>SSD SATA.</summary>
    SolidState,
    /// <summary>Disque dur mécanique.</summary>
    HardDisk,
    /// <summary>Type non déterminé.</summary>
    Unknown
}

/// <summary>Adéquation du support au stockage des jeux.</summary>
public enum GameDriveVerdict { Ideal, Good, UpgradeRecommended, Unknown }

/// <summary>Bilan du support de jeu + conseil guidé.</summary>
public sealed record GameDriveAssessment(
    GameDriveVerdict Verdict,
    DriveMediaClass Media,
    string Guidance);

/// <summary>
/// Conseille PUREMENT sur le SUPPORT (NVMe / SSD / HDD) qui héberge les jeux, à partir du type de média
/// exposé par l'inventaire (fiche 46, thème stockage). Un SSD raccourcit les chargements et réduit les
/// à-coups de streaming de textures/shaders dans les jeux récents ; un HDD les allonge.
///
/// <para><b>Honnêteté (fiche 00) :</b> passer sur SSD améliore surtout le CONFORT (chargements, saccades
/// de streaming), PAS le nombre de FPS soutenu ; le gain d'un NVMe sur un SSD SATA est souvent marginal en
/// jeu. Le déplacement d'un jeu reste GUIDÉ (manuel ou via le launcher), l'application ne déplace rien ;
/// un type de média inconnu reste « inconnu ». Normalisation tolérante (chaînes constructeur ou codes
/// numériques MSFT_PhysicalDisk 3=HDD / 4=SSD / 5=SCM).</para>
/// </summary>
public static class GameDriveMediaAdvisor
{
    /// <summary>Classe le type de média brut (chaîne constructeur ou code) en NVMe / SSD / HDD / Inconnu.</summary>
    public static DriveMediaClass Classify(string? mediaType)
    {
        if (string.IsNullOrWhiteSpace(mediaType))
            return DriveMediaClass.Unknown;

        var v = mediaType.Trim().ToLowerInvariant();

        if (v.Contains("nvme") || v == "5")
            return DriveMediaClass.Nvme;
        if (v.Contains("ssd") || v.Contains("solid") || v == "4")
            return DriveMediaClass.SolidState;
        if (v.Contains("hdd") || v.Contains("hard") || v.Contains("spinning") || v.Contains("rotational") || v == "3")
            return DriveMediaClass.HardDisk;

        return DriveMediaClass.Unknown;
    }

    public static GameDriveAssessment Assess(string? mediaType)
    {
        var media = Classify(mediaType);
        var verdict = media switch
        {
            DriveMediaClass.Nvme => GameDriveVerdict.Ideal,
            DriveMediaClass.SolidState => GameDriveVerdict.Good,
            DriveMediaClass.HardDisk => GameDriveVerdict.UpgradeRecommended,
            _ => GameDriveVerdict.Unknown
        };

        var guidance = media switch
        {
            DriveMediaClass.Nvme =>
                "Disque NVMe : idéal pour les jeux — chargements rapides et moins d'à-coups de streaming de " +
                "textures. Par rapport à un SSD SATA, le gain en jeu est souvent marginal. Pas de FPS " +
                "supplémentaires en soi.",
            DriveMediaClass.SolidState =>
                "SSD : très bon pour les jeux — chargements courts, moins de saccades au streaming des " +
                "textures/shaders. Un NVMe n'apporterait qu'un gain marginal. Ce n'est pas un gain de FPS.",
            DriveMediaClass.HardDisk =>
                "Disque dur (HDD) pour les jeux : chargements longs et à-coups possibles au streaming des textures " +
                "dans les jeux récents. Déplacer les jeux vers un SSD est le gain de confort le plus net — sans " +
                "augmenter les FPS en soi (déplacement guidé : manuel ou via le launcher).",
            _ =>
                "Type de disque indéterminé : impossible de conseiller pour le stockage des jeux."
        };

        return new GameDriveAssessment(verdict, media, guidance);
    }
}
