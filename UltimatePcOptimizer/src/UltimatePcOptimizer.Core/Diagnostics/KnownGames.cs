using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Catalog of games the optimizer can recognise (spec fiche 63). Adding an entry here
/// is all that is needed for detection to pick it up. Hints are matched case-insensitively.
/// </summary>
public static class KnownGames
{
    public static readonly IReadOnlyList<KnownGame> Catalog = new[]
    {
        new KnownGame("fortnite", "Fortnite",
            new[] { "fortnite" },
            new[] { "FortniteClient-Win64-Shipping.exe", "FortniteLauncher.exe" }),
        new KnownGame("valorant", "VALORANT",
            new[] { "valorant", "riot" },
            new[] { "VALORANT.exe", "VALORANT-Win64-Shipping.exe", "RiotClientServices.exe" }),
        new KnownGame("cs2", "Counter-Strike 2",
            new[] { "counter-strike", "cs2" },
            new[] { "cs2.exe" }),
        new KnownGame("apex", "Apex Legends",
            new[] { "apex legends" },
            new[] { "r5apex.exe" }),
        new KnownGame("overwatch", "Overwatch 2",
            new[] { "overwatch" },
            new[] { "Overwatch.exe" }),
        new KnownGame("lol", "League of Legends",
            new[] { "league of legends" },
            new[] { "LeagueClient.exe", "League of Legends.exe" }),
    };
}
