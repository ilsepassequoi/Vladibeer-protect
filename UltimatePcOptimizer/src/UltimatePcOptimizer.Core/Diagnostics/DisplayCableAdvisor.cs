namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur la qualité / certification du câble d'affichage.</summary>
public enum DisplayCableVerdict
{
    /// <summary>Pas de problème de signal et câble certifié pour le mode : rien à faire.</summary>
    NoIssueCertifiedFine,
    /// <summary>Pas de problème mais câble non certifié pour le mode : fonctionne, garder une marge.</summary>
    WorksButUnratedKeepSpare,
    /// <summary>Problèmes de signal + câble non certifié/inconnu : le remplacer par un câble certifié.</summary>
    ReplaceWithCertified,
    /// <summary>Problèmes de signal malgré un câble certifié : reconnecter / tester un autre câble.</summary>
    CertifiedButIssuesReseatOrSwap
}

/// <summary>Bilan de la qualité du câble d'affichage + conseil guidé.</summary>
public sealed record DisplayCableAdvice(
    DisplayCableVerdict Verdict,
    bool ChangeSuggested,
    string Advice);

/// <summary>
/// Conseille PUREMENT, piloté par le SYMPTÔME, sur la QUALITÉ / CERTIFICATION du CÂBLE d'affichage — le support
/// PHYSIQUE qui peut défaillir même quand le lien est en théorie suffisant —, d'après des problèmes de signal
/// observés (coupures, flashs noirs, scintillement, impossibilité d'atteindre la fréquence/résolution nominale)
/// et le fait que le câble soit certifié/noté pour le mode visé (spec fiche 23 — affichage + règle de vérité
/// fiche 00).
///
/// <para>Position honnête :
/// <list type="bullet">
/// <item>Un câble endommagé, trop long ou non certifié peut couper le signal, faire scintiller/flasher
/// l'image, empêcher d'atteindre la fréquence nominale, ou faire RETOMBER le GPU sur un mode inférieur
/// (fréquence réduite, sous-échantillonnage chroma).</item>
/// <item>HDMI et DisplayPort ont des paliers de certification (p. ex. HDMI « Ultra High Speed », DisplayPort
/// certifié) ; pour une haute résolution + haute fréquence il faut un câble noté pour ce débit.</item>
/// <item>Échanger pour un câble certifié connu bon (ou plus court) est un test de PREMIÈRE intention, peu
/// coûteux. Cela N'AJOUTE PAS de performance : cela RESTAURE / permet le signal prévu.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS. Piloté par le symptôme. Guidé ; l'application ne
/// touche à rien. Distinct de <see cref="DisplayLinkBandwidthAdvisor"/> (calcul de CAPACITÉ du lien vs mode) et
/// de <see cref="DisplayOutputPortAdvisor"/> (câble branché sur le bon PORT, GPU dédié vs intégré).</para>
/// </summary>
public static class DisplayCableAdvisor
{
    private const string Guidance =
        " Test guidé et réversible (échanger/reconnecter le câble) ; l'application ne touche à rien. Cela " +
        "restaure le signal prévu, ce n'est pas un gain de performance : aucune promesse de FPS.";

    public static DisplayCableAdvice Advise(bool signalIssuesObserved, bool cableCertifiedForMode)
    {
        if (signalIssuesObserved && !cableCertifiedForMode)
        {
            return new DisplayCableAdvice(DisplayCableVerdict.ReplaceWithCertified, true,
                "Problèmes de signal (coupures, flashs noirs, scintillement, ou fréquence nominale " +
                "inatteignable) avec un câble non certifié ou inconnu : remplacez-le par un câble certifié " +
                "connu bon, plus court si le vôtre est long. C'est le test le moins cher et un coupable " +
                "probable." + Guidance);
        }

        if (signalIssuesObserved)
        {
            return new DisplayCableAdvice(DisplayCableVerdict.CertifiedButIssuesReseatOrSwap, true,
                "Problèmes de signal malgré un câble certifié : il peut tout de même être endommagé ou mal " +
                "enfiché. Reconnectez fermement les deux extrémités, testez un autre câble certifié ou un autre " +
                "port pour isoler ; si cela persiste, regardez le pilote GPU et la dalle." + Guidance);
        }

        if (!cableCertifiedForMode)
        {
            return new DisplayCableAdvice(DisplayCableVerdict.WorksButUnratedKeepSpare, false,
                "Pas de problème de signal mais le câble n'est pas certifié pour ce mode : il fonctionne " +
                "actuellement, mais pourrait limiter ou faire scintiller l'image si vous poussez la " +
                "résolution/fréquence. Gardez un câble certifié en tête." + Guidance);
        }

        return new DisplayCableAdvice(DisplayCableVerdict.NoIssueCertifiedFine, false,
            "Pas de problème de signal et câble certifié pour le mode : rien à faire côté câble." + Guidance);
    }
}
