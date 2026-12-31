namespace UltimatePcOptimizer.Core.Models;

/// <summary>
/// How much we trust a collected value, per spec fiche 11/18:
/// every datum is tied to its source, timestamp, reliability and availability.
/// </summary>
public enum DataReliability
{
    /// <summary>The value could not be obtained from any supported source.</summary>
    Unavailable,
    /// <summary>Read, but the source is known to be sometimes wrong (e.g. SMBIOS, fiche 21).</summary>
    LowConfidence,
    /// <summary>Reported by a documented OS/vendor API.</summary>
    Reported,
    /// <summary>Directly measured by us during this run.</summary>
    Measured
}

/// <summary>
/// A single value carrying its provenance. The spec forbids inventing data
/// (fiche 07: "ne sont pas inventées") and requires that every displayed value
/// names an identified source. Unavailable data must say so, never be guessed.
/// </summary>
public sealed record SourcedValue<T>(
    T? Value,
    DataReliability Reliability,
    string Source,
    DateTimeOffset CollectedAt)
{
    public bool IsAvailable => Reliability != DataReliability.Unavailable && Value is not null;

    public static SourcedValue<T> Missing(string source, DateTimeOffset at) =>
        new(default, DataReliability.Unavailable, source, at);

    public static SourcedValue<T> From(T value, string source, DateTimeOffset at,
        DataReliability reliability = DataReliability.Reported) =>
        new(value, reliability, source, at);

    public override string ToString() =>
        IsAvailable ? $"{Value} ({Reliability} · {Source})" : $"— (indisponible · {Source})";
}
