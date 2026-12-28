namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau d'autoajustement (autotuning) de la fenêtre de réception TCP de Windows.</summary>
public enum TcpAutotuningLevel
{
    /// <summary>Normal : défaut recommandé.</summary>
    Normal,
    /// <summary>Désactivé.</summary>
    Disabled,
    /// <summary>Restreint.</summary>
    Restricted,
    /// <summary>Fortement restreint.</summary>
    HighlyRestricted,
    /// <summary>Expérimental.</summary>
    Experimental,
    /// <summary>Niveau inconnu / non lu.</summary>
    Unknown
}

/// <summary>Verdict sur l'autoajustement TCP.</summary>
public enum TcpAutotuningVerdict
{
    /// <summary>Normal : défaut recommandé, rien à faire.</summary>
    NormalDefaultKeep,
    /// <summary>Limité/désactivé sans raison : réactiver (placebo qui bride le débit).</summary>
    RestrictedReenable,
    /// <summary>Limité/désactivé en contournement d'un équipement défectueux confirmé : accepté.</summary>
    RestrictedWorkaroundForBrokenMiddlebox,
    /// <summary>Expérimental : revenir à Normal.</summary>
    ExperimentalReturnToNormal,
    /// <summary>Niveau inconnu : pas de conseil.</summary>
    UnknownCannotJudge
}

/// <summary>Bilan de l'autoajustement TCP + conseil guidé.</summary>
public sealed record TcpAutotuningAdvice(
    TcpAutotuningVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, de façon ANTI-PLACEBO, sur l'AUTOAJUSTEMENT (autotuning) de la fenêtre de réception
/// TCP de Windows (`netsh int tcp set global autotuninglevel`) — qui adapte la taille de la fenêtre TCP au
/// produit bande passante × délai de la connexion — d'après le niveau configuré et la présence d'un
/// équipement réseau DÉFECTUEUX confirmé (spec fiche 85 — saturation de ligne / réseau + règle de vérité
/// fiche 00).
///
/// <para>Position honnête : « Normal » est le défaut et le BON choix — l'autotuning laisse les
/// téléchargements et flux utiliser toute la bande passante, surtout sur les liens à latence/débit élevés.
/// Les guides qui disent « désactiver l'autotuning TCP pour baisser le ping en jeu » ont TORT : le trafic de
/// jeu tient dans de petits paquets (souvent UDP) auxquels l'autotuning N'AJOUTE PAS de latence, tandis que
/// le désactiver BRIDE le débit (téléchargements lents, flux qui mettent en mémoire tampon). Le seul cas
/// légitime d'un niveau restreint est le CONTOURNEMENT d'un routeur/pare-feu ancien qui gère mal la mise à
/// l'échelle de fenêtre (connexions qui se figent) — mais c'est un bug de l'équipement, pas une
/// optimisation.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS ni de baisse de ping — l'autotuning agit sur le
/// DÉBIT, pas sur la latence du jeu. Réglage réseau global administrateur (`netsh int tcp`), guidé et
/// réversible ; l'application oriente seulement. Distinct de <see cref="NagleAdvisor"/> (algorithme de Nagle)
/// et de <see cref="NetworkAdapterTuningAdvisor"/> (réglages de la carte réseau).</para>
/// </summary>
public static class TcpAutotuningAdvisor
{
    private const string Guidance =
        " Réglage réseau global administrateur (`netsh int tcp set global autotuninglevel=normal`), guidé et " +
        "réversible ; l'application oriente seulement. L'autotuning agit sur le débit, pas la latence du jeu : " +
        "aucune promesse de FPS ni de baisse de ping.";

    public static TcpAutotuningAdvice Advise(TcpAutotuningLevel level, bool confirmedBrokenMiddlebox)
    {
        switch (level)
        {
            case TcpAutotuningLevel.Normal:
                return new TcpAutotuningAdvice(TcpAutotuningVerdict.NormalDefaultKeep, false,
                    "Autotuning TCP sur « Normal » : c'est le défaut recommandé. Il adapte la fenêtre de " +
                    "réception pour utiliser toute la bande passante et n'ajoute aucune latence au trafic de " +
                    "jeu. Rien à faire." + Guidance);

            case TcpAutotuningLevel.Experimental:
                return new TcpAutotuningAdvice(TcpAutotuningVerdict.ExperimentalReturnToNormal, true,
                    "Autotuning TCP sur « Expérimental » : ce n'est pas un réglage de jeu et il peut se " +
                    "comporter de façon imprévisible. Revenez à « Normal »." + Guidance);

            case TcpAutotuningLevel.Unknown:
                return new TcpAutotuningAdvice(TcpAutotuningVerdict.UnknownCannotJudge, false,
                    "Niveau d'autotuning TCP inconnu (non lu) : impossible de conseiller sans la valeur réelle." +
                    Guidance);

            default: // Disabled / Restricted / HighlyRestricted
                return confirmedBrokenMiddlebox
                    ? new TcpAutotuningAdvice(TcpAutotuningVerdict.RestrictedWorkaroundForBrokenMiddlebox, false,
                        "Autotuning TCP limité/désactivé en contournement d'un routeur/pare-feu défectueux " +
                        "confirmé (connexions qui se figent sur la mise à l'échelle de fenêtre) : c'est un " +
                        "contournement légitime, mais le vrai correctif est le firmware/équipement réseau." +
                        Guidance)
                    : new TcpAutotuningAdvice(TcpAutotuningVerdict.RestrictedReenable, true,
                        "Autotuning TCP limité/désactivé sans raison : c'est un placebo répandu « pour baisser " +
                        "le ping » qui en réalité BRIDE le débit (téléchargements lents, flux en mémoire " +
                        "tampon) sans rien changer à la latence du jeu. Revenez à « Normal »." + Guidance);
        }
    }
}
