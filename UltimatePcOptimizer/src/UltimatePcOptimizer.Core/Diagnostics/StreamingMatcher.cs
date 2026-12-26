using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Diagnostics;

/// <summary>
/// Pure detection of streaming tools from installed software (spec fiche 71). The
/// Windows side passes the set of tool ids whose config folder was found on disk.
/// </summary>
public static class StreamingMatcher
{
    public static readonly IReadOnlyList<KnownStreamingTool> Catalog = new[]
    {
        new KnownStreamingTool("obs", "OBS Studio", new[] { "obs studio", "obs-studio" }),
        new KnownStreamingTool("streamlabs", "Streamlabs Desktop", new[] { "streamlabs" }),
        new KnownStreamingTool("xsplit", "XSplit", new[] { "xsplit" }),
    };

    public static IReadOnlyList<StreamingToolInfo> Match(
        IEnumerable<SoftwareEntry> software,
        ISet<string>? configPresentIds = null,
        IReadOnlyList<KnownStreamingTool>? catalog = null)
    {
        catalog ??= Catalog;
        configPresentIds ??= new HashSet<string>();
        var softwareList = software.ToList();
        var found = new Dictionary<string, StreamingToolInfo>(StringComparer.Ordinal);

        foreach (var tool in catalog)
        {
            foreach (var s in softwareList)
            {
                if (tool.NameHints.Any(h => s.Name.Contains(h, StringComparison.OrdinalIgnoreCase)))
                {
                    found.TryAdd(tool.Id, new StreamingToolInfo(
                        tool.Id, tool.DisplayName, configPresentIds.Contains(tool.Id),
                        $"Logiciel installé : {s.Name}"));
                    break;
                }
            }
        }
        return found.Values.OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }
}
