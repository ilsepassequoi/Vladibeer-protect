namespace UltimatePcOptimizer.Core.Models;

/// <summary>A streaming/broadcast tool the optimizer recognises (spec fiche 71).</summary>
public sealed record KnownStreamingTool(string Id, string DisplayName, IReadOnlyList<string> NameHints);

/// <summary>
/// A detected streaming tool (spec fiche 71). Read-only identification; the app never
/// edits OBS profiles or scenes — it backs them up and guides (fiches 72–80, à venir).
/// </summary>
public sealed record StreamingToolInfo(string Id, string Name, bool ConfigPresent, string DetectedVia);
