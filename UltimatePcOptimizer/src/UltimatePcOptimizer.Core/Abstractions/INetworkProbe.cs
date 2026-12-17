using UltimatePcOptimizer.Core.Models;

namespace UltimatePcOptimizer.Core.Abstractions;

/// <summary>
/// Low-level network measurement, behind an interface so the diagnostic logic is
/// testable without real network access (spec fiche 09). The Windows implementation
/// uses System.Net ping and DNS; tests use a deterministic fake.
/// </summary>
public interface INetworkProbe
{
    Task<PingResult> PingAsync(string host, int count, int timeoutMs, CancellationToken ct = default);
    Task<DnsResult> ResolveAsync(string host, CancellationToken ct = default);
}
