namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>Niveau de préparation d'une session en ligne (joignabilité + choix de serveur).</summary>
public enum OnlineSessionReadiness
{
    /// <summary>Aucune action de joignabilité ni de région n'est suggérée : session prête.</summary>
    Ready,
    /// <summary>Au moins une action (type de NAT ou région) gagnerait à être menée.</summary>
    ActionWouldImprove
}

/// <summary>Bilan composé de la préparation d'une session en ligne (NAT + région).</summary>
public sealed record OnlineSessionAssessment(
    OnlineSessionReadiness Readiness,
    string PrimaryStep,
    string Summary);

/// <summary>
/// COMPOSE, sans rien recalculer, les deux leviers de la préparation d'une SESSION EN LIGNE — la JOIGNABILITÉ
/// via le type de NAT (<see cref="NatTypeAdvisor"/>) et le CHOIX DE RÉGION / serveur (<see cref="ServerRegionAdvisor"/>)
/// — en UN niveau de préparation lisible + UNE étape prioritaire, pour répondre à « puis-je rejoindre/héberger,
/// et sur quel serveur ? » (spec fiche 82/83 — réseau + règle de vérité fiche 00).
///
/// <para>Ordre honnête : d'abord la JOIGNABILITÉ (si un NAT strict empêche de rejoindre ou d'héberger, le choix
/// du serveur est secondaire), puis la RÉGION (ping). L'étape mise en avant reprend MOT POUR MOT le conseil
/// dominant déjà vérifié ; le résumé n'énumère que des verdicts et rappelle l'ordre.</para>
///
/// <para>Axe distinct de la QUALITÉ du lien (latence/gigue/pertes et bufferbloat), couverte séparément par
/// <see cref="NetworkReadinessReport"/> : ici on traite la REACHABILITÉ de session et le choix de serveur,
/// pas la qualité de la ligne.</para>
///
/// <para><b>Honnêteté (fiche 00) :</b> aucune promesse de FPS — il s'agit de connectivité et de ping, pas de
/// cadence. Ce n'est pas un conseiller (hors garde-fou de catalogue) mais il porte son propre test
/// anti-promesse de FPS. L'application ne fait rien et guide (routeur / menu du jeu laissés à l'utilisateur).</para>
/// </summary>
public static class OnlineSessionReport
{
    public static OnlineSessionAssessment Evaluate(NatTypeAdvice nat, ServerRegionAdvice region)
    {
        ArgumentNullException.ThrowIfNull(nat);
        ArgumentNullException.ThrowIfNull(region);

        bool anyAction = nat.ChangeSuggested || region.ChangeSuggested;
        OnlineSessionReadiness readiness =
            anyAction ? OnlineSessionReadiness.ActionWouldImprove : OnlineSessionReadiness.Ready;

        // Étape dominante, joignabilité d'abord puis région ; reprise MOT POUR MOT.
        string step =
            nat.ChangeSuggested ? nat.Advice
            : region.ChangeSuggested ? region.Advice
            : nat.Advice; // foundational : l'état de joignabilité résume la situation quand rien n'est à faire

        return new OnlineSessionAssessment(readiness, step, BuildSummary(nat, region));
    }

    private static string BuildSummary(NatTypeAdvice nat, ServerRegionAdvice region)
    {
        string natLabel = nat.Verdict switch
        {
            NatTypeVerdict.OpenNothingToDo => "NAT ouvert",
            NatTypeVerdict.OpenIssuesLookElsewhere => "NAT ouvert (voir ailleurs)",
            NatTypeVerdict.ModerateUsuallyFine => "NAT modere ok",
            NatTypeVerdict.ModerateOpenUpIfIssues => "NAT modere a ouvrir",
            NatTypeVerdict.StrictFix => "NAT strict a ouvrir",
            _ => "NAT a verifier"
        };

        string regionLabel = region.Verdict switch
        {
            ServerRegionVerdict.PingFineNoChange => "region ok",
            ServerRegionVerdict.SwitchToNearest => "region a rapprocher",
            _ => "region ok (voir connexion)"
        };

        string priority =
            nat.ChangeSuggested ? "Priorite : la joignabilite (type de NAT)."
            : region.ChangeSuggested ? "Priorite : la region (ping)."
            : "Session en ligne prete.";

        return $"Session en ligne : {natLabel} \u00b7 {regionLabel}. {priority} " +
               "Ordre : joignabilite \u2192 region (ping).";
    }
}
