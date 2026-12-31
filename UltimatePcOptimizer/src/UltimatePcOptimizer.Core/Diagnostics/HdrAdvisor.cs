using UltimatePcOptimizer.Core.Rules;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Verdict sur le HDR Windows vis-à-vis du support écran et du scénario.</summary>
public enum HdrVerdict
{
    /// <summary>Écran non compatible HDR : le HDR Windows n'a pas d'effet.</summary>
    NotSupported,
    /// <summary>Écran compatible mais HDR désactivé : choix valable, préférence.</summary>
    SupportedButOff,
    /// <summary>HDR activé : penser à la calibration SDR et à la latence éventuelle.</summary>
    OnMindSdrAndLatency
}

/// <summary>Bilan du HDR + conseil guidé.</summary>
public sealed record HdrAdvice(HdrVerdict Verdict, string Advice);

/// <summary>
/// Conseille PUREMENT sur le HDR Windows (réglage « Utiliser le HDR ») selon le support de l'écran et le
/// scénario d'usage (spec fiche 23, affichage). Distinct de <see cref="ColorRangeAdvisor"/> (plage RGB
/// complète/limitée) : ici il s'agit de l'activation du HDR et de ses contreparties.
///
/// <para>Points honnêtes :
/// <list type="bullet">
/// <item>Le HDR améliore le rendu des contenus HDR, mais il peut DÉLAVER ou sursaturer le bureau et les
/// contenus SDR s'il n'est pas calibré (application « Étalonnage de l'écran HDR » de Windows règle la
/// luminosité des contenus SDR).</item>
/// <item>L'Auto HDR peut embellir certains jeux SDR, mais le résultat VARIE d'un titre à l'autre.</item>
/// <item>Sur certaines dalles, activer le HDR ajoute un peu de latence d'affichage — à vérifier en
/// compétition.</item>
/// </list></para>
///
/// <para><b>Honnêteté (fiche 00) :</b> c'est une affaire de QUALITÉ d'image et de PRÉFÉRENCE, jamais de FPS
/// (le HDR ne change pas le débit d'images). L'application ne modifie pas le réglage : elle oriente, de façon
/// guidée et réversible, vers Paramètres → Système → Affichage → HDR. Les entrées booléennes sont toujours
/// valides : pas d'état « inconnu ». Un écran non compatible → verdict dédié, sans faux conseil.</para>
/// </summary>
public static class HdrAdvisor
{
    private const string Guidance =
        " Réglage guidé : Paramètres → Système → Affichage → HDR. L'application ne modifie rien. " +
        "Aucune promesse de FPS.";

    public static HdrAdvice Advise(bool displaySupportsHdr, bool hdrEnabledOnDesktop, UsageScenario scenario)
    {
        bool competitive = scenario is UsageScenario.Competitive;
        bool creatorScenario = scenario is UsageScenario.Streaming or UsageScenario.Mixed;

        if (!displaySupportsHdr)
        {
            return new HdrAdvice(HdrVerdict.NotSupported,
                "Votre écran n'est pas détecté comme compatible HDR : le HDR Windows est indisponible ou sans " +
                "effet. Rien à faire. Le HDR concerne le rendu d'image, pas la performance. Aucune promesse de FPS.");
        }

        if (!hdrEnabledOnDesktop)
        {
            string note = competitive
                ? " En compétition, beaucoup le laissent désactivé pour un rendu constant et pour éviter toute " +
                  "latence d'affichage supplémentaire."
                : creatorScenario
                    ? " Pour capturer ou visionner du contenu HDR, l'activer peut valoir le coup si votre chaîne de " +
                      "streaming gère le HDR de bout en bout — sinon une capture SDR issue d'un bureau HDR peut " +
                      "paraître délavée."
                    : " À activer par préférence, puis calibrer.";
            return new HdrAdvice(HdrVerdict.SupportedButOff,
                "Votre écran gère le HDR mais il est désactivé sous Windows. C'est un choix valable : le HDR " +
                "embellit les contenus HDR mais peut délaver ou sursaturer le bureau et les contenus SDR s'il " +
                "n'est pas calibré, et sur certaines dalles il ajoute un peu de latence d'affichage." + note +
                " Sinon, laissez tel quel." + Guidance);
        }

        string onNote = competitive
            ? " En compétition, vérifiez que le HDR n'ajoute pas de latence d'affichage sur votre dalle ; au " +
              "moindre doute, comparez manette en main avec et sans."
            : creatorScenario
                ? " Pour le streaming, assurez-vous que votre capture/encodage gère réellement le HDR, sinon une " +
                  "conversion SDR mal calibrée paraîtra délavée à vos spectateurs."
                : " Si le bureau ou les jeux SDR paraissent ternes, c'est presque toujours une question de " +
                  "calibration, pas un défaut du HDR.";
        return new HdrAdvice(HdrVerdict.OnMindSdrAndLatency,
            "Le HDR est activé. Pensez à calibrer la luminosité des contenus SDR (application « Étalonnage de " +
            "l'écran HDR » de Windows) pour que le bureau et les jeux SDR ne paraissent pas délavés ou " +
            "sursaturés ; l'Auto HDR peut embellir certains jeux SDR mais le résultat varie d'un titre à " +
            "l'autre." + onNote + " Affaire de qualité d'image et de préférence, jamais de FPS." + Guidance);
    }
}
