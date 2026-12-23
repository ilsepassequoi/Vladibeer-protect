using System.Globalization;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Résultat du décodage d'une capture PresentMon : la liste des temps par image (ms, dans l'ordre),
/// le nombre d'images abandonnées (« dropped »), le nom de l'application si la colonne existe, et le
/// nombre de lignes illisibles ignorées. <see cref="FrametimeColumnFound"/> dit si une colonne de
/// temps par image a été reconnue dans l'en-tête.
/// </summary>
public sealed record PresentMonCapture(
    IReadOnlyList<double> FrametimesMs,
    int DroppedFrames,
    string? Application,
    int MalformedRows,
    bool FrametimeColumnFound)
{
    /// <summary>Vrai s'il y a au moins un temps par image exploitable.</summary>
    public bool IsUsable => FrametimeColumnFound && FrametimesMs.Count > 0;
}

/// <summary>
/// Décodeur PUR de la sortie CSV de PresentMon en temps par image, pour alimenter
/// <see cref="FrametimeAnalyzer"/> et <see cref="FrametimeComparer"/> (fiches 92–94).
///
/// <para><b>Honnêteté (fiche 00) :</b> ceci ne fait que <i>lire</i> un CSV déjà produit. La capture
/// elle-même (lancer PresentMon / l'ETW) est une étape Windows qui reste 🔲 et n'est pas simulée ici.
/// Le décodeur n'invente aucune image : il saute les lignes illisibles (et les compte), ignore les
/// temps non finis ou ≤ 0, et signale clairement quand aucune colonne de temps par image n'est
/// présente plutôt que de renvoyer des données inventées.</para>
///
/// <para>On repère la colonne de temps par image par son en-tête, insensible à la casse, dans l'ordre
/// de préférence : <c>msBetweenPresents</c> (la mesure canonique de PresentMon), puis <c>FrameTime</c>,
/// puis <c>msBetweenDisplayChange</c>. Les nombres sont lus en culture invariante (séparateur « . »).
/// Le découpage est un simple découpage par virgule : la sortie de PresentMon ne met pas ses champs
/// entre guillemets.</para>
/// </summary>
public static class PresentMonCsvParser
{
    private static readonly string[] FrametimeHeaders =
    {
        "msbetweenpresents", "frametime", "msbetweendisplaychange"
    };

    /// <summary>Décode <paramref name="csv"/>. Ne lève jamais sur un contenu mal formé : il est compté.</summary>
    public static PresentMonCapture Parse(string csv)
    {
        ArgumentNullException.ThrowIfNull(csv);

        var lines = csv.Split('\n');

        int i = 0;
        string[]? header = null;
        for (; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (line.Length == 0) continue;
            header = line.Split(',');
            i++;
            break;
        }

        if (header is null)
            return new PresentMonCapture(Array.Empty<double>(), 0, null, 0, false);

        var index = BuildIndex(header);

        int ftCol = -1;
        foreach (var h in FrametimeHeaders)
            if (index.TryGetValue(h, out var idx)) { ftCol = idx; break; }

        if (ftCol < 0)
            return new PresentMonCapture(Array.Empty<double>(), 0, null, 0, false);

        int appCol = index.TryGetValue("application", out var ac) ? ac : -1;
        int droppedCol = index.TryGetValue("dropped", out var dc) ? dc : -1;

        var frametimes = new List<double>();
        int dropped = 0, malformed = 0;
        string? app = null;

        for (; i < lines.Length; i++)
        {
            var raw = lines[i].Trim();
            if (raw.Length == 0) continue;

            var cells = raw.Split(',');
            if (cells.Length <= ftCol) { malformed++; continue; }

            if (!double.TryParse(cells[ftCol].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var ms))
            {
                malformed++;
                continue;
            }

            if (droppedCol >= 0 && droppedCol < cells.Length && IsDropped(cells[droppedCol]))
                dropped++;

            if (app is null && appCol >= 0 && appCol < cells.Length)
            {
                var v = cells[appCol].Trim();
                if (v.Length > 0) app = v;
            }

            if (double.IsFinite(ms) && ms > 0)
                frametimes.Add(ms);
        }

        return new PresentMonCapture(frametimes, dropped, app, malformed, true);
    }

    private static bool IsDropped(string cell)
    {
        var v = cell.Trim();
        return v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase);
    }

    private static Dictionary<string, int> BuildIndex(string[] header)
    {
        var map = new Dictionary<string, int>();
        for (int c = 0; c < header.Length; c++)
        {
            var key = header[c].Trim().ToLowerInvariant();
            if (key.Length > 0 && !map.ContainsKey(key)) map[key] = c;
        }
        return map;
    }
}
