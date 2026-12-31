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
/// Décodage d'une capture PresentMon regroupée PAR APPLICATION. PresentMon enregistre toutes les
/// applications qui présentent une image en même temps (le jeu, mais aussi un overlay ou le
/// compositeur du bureau). Pour analyser le bon processus, il faut séparer ses images de celles des
/// autres. <see cref="Primary"/> renvoie l'application ayant le plus d'images — en pratique le jeu.
/// </summary>
public sealed record PresentMonMultiCapture(
    IReadOnlyDictionary<string, PresentMonCapture> ByApplication,
    int MalformedRows,
    bool FrametimeColumnFound,
    bool ApplicationColumnFound)
{
    /// <summary>Nom de l'application ayant le plus d'images (départage stable par ordre du nom), ou null.</summary>
    public string? PrimaryApplication => ByApplication.Count == 0
        ? null
        : ByApplication
            .OrderByDescending(kv => kv.Value.FrametimesMs.Count)
            .ThenBy(kv => kv.Key, StringComparer.Ordinal)
            .First().Key;

    /// <summary>Capture de l'application principale (voir <see cref="PrimaryApplication"/>), ou null.</summary>
    public PresentMonCapture? Primary =>
        PrimaryApplication is { } name ? ByApplication[name] : null;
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

    /// <summary>
    /// Décode <paramref name="csv"/> en une seule capture, toutes applications confondues.
    /// Pour un CSV mono-application c'est suffisant ; sinon préférez <see cref="ParseByApplication"/>.
    /// Ne lève jamais sur un contenu mal formé : il est compté.
    /// </summary>
    public static PresentMonCapture Parse(string csv)
    {
        ArgumentNullException.ThrowIfNull(csv);

        var layout = ReadLayout(csv);
        if (!layout.HeaderPresent || layout.FtCol < 0)
            return new PresentMonCapture(Array.Empty<double>(), 0, null, 0, false);

        var frametimes = new List<double>();
        int dropped = 0, malformed = 0;
        string? app = null;

        for (int i = layout.FirstDataLine; i < layout.Lines.Length; i++)
        {
            var raw = layout.Lines[i].Trim();
            if (raw.Length == 0) continue;

            var cells = raw.Split(',');
            if (cells.Length <= layout.FtCol) { malformed++; continue; }

            if (!double.TryParse(cells[layout.FtCol].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var ms))
            {
                malformed++;
                continue;
            }

            if (layout.DroppedCol >= 0 && layout.DroppedCol < cells.Length && IsDropped(cells[layout.DroppedCol]))
                dropped++;

            if (app is null && layout.AppCol >= 0 && layout.AppCol < cells.Length)
            {
                var v = cells[layout.AppCol].Trim();
                if (v.Length > 0) app = v;
            }

            if (double.IsFinite(ms) && ms > 0)
                frametimes.Add(ms);
        }

        return new PresentMonCapture(frametimes, dropped, app, malformed, true);
    }

    /// <summary>
    /// Décode <paramref name="csv"/> en regroupant les images par application. Nécessite une colonne
    /// <c>Application</c> : sans elle, <see cref="PresentMonMultiCapture.ApplicationColumnFound"/> est
    /// faux et le regroupement est vide (utilisez alors <see cref="Parse"/>). Les lignes sans nom
    /// d'application ne sont rattachées à aucun processus. Ne lève jamais sur un contenu mal formé.
    /// </summary>
    public static PresentMonMultiCapture ParseByApplication(string csv)
    {
        ArgumentNullException.ThrowIfNull(csv);

        var empty = new Dictionary<string, PresentMonCapture>(StringComparer.Ordinal);
        var layout = ReadLayout(csv);

        if (!layout.HeaderPresent || layout.FtCol < 0)
            return new PresentMonMultiCapture(empty, 0, false, layout.AppCol >= 0);
        if (layout.AppCol < 0)
            return new PresentMonMultiCapture(empty, 0, true, false);

        var frametimes = new Dictionary<string, List<double>>(StringComparer.Ordinal);
        var dropped = new Dictionary<string, int>(StringComparer.Ordinal);
        int malformed = 0;

        for (int i = layout.FirstDataLine; i < layout.Lines.Length; i++)
        {
            var raw = layout.Lines[i].Trim();
            if (raw.Length == 0) continue;

            var cells = raw.Split(',');
            if (cells.Length <= layout.FtCol || cells.Length <= layout.AppCol) { malformed++; continue; }

            if (!double.TryParse(cells[layout.FtCol].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var ms))
            {
                malformed++;
                continue;
            }

            var appName = cells[layout.AppCol].Trim();
            if (appName.Length == 0) continue; // non rattachable à un processus identifié

            if (!frametimes.ContainsKey(appName))
            {
                frametimes[appName] = new List<double>();
                dropped[appName] = 0;
            }

            if (layout.DroppedCol >= 0 && layout.DroppedCol < cells.Length && IsDropped(cells[layout.DroppedCol]))
                dropped[appName]++;

            if (double.IsFinite(ms) && ms > 0)
                frametimes[appName].Add(ms);
        }

        var byApp = new Dictionary<string, PresentMonCapture>(StringComparer.Ordinal);
        foreach (var kv in frametimes)
            byApp[kv.Key] = new PresentMonCapture(kv.Value, dropped[kv.Key], kv.Key, 0, true);

        return new PresentMonMultiCapture(byApp, malformed, true, true);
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

    /// <summary>En-tête localisé + indices des colonnes utiles, partagé par les deux décodeurs.</summary>
    private readonly record struct Layout(
        string[] Lines, int FirstDataLine, int FtCol, int AppCol, int DroppedCol, bool HeaderPresent);

    private static Layout ReadLayout(string csv)
    {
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
            return new Layout(lines, i, -1, -1, -1, false);

        var index = BuildIndex(header);

        int ftCol = -1;
        foreach (var h in FrametimeHeaders)
            if (index.TryGetValue(h, out var idx)) { ftCol = idx; break; }

        int appCol = index.TryGetValue("application", out var ac) ? ac : -1;
        int droppedCol = index.TryGetValue("dropped", out var dc) ? dc : -1;

        return new Layout(lines, i, ftCol, appCol, droppedCol, true);
    }
}
