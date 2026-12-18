using UltimatePcOptimizer.Core.Diagnostics;
using UltimatePcOptimizer.Core.Models;
using UltimatePcOptimizer.Core.Reporting;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class NetworkReportTests
{
    private static NetworkDiagnostics Diag() => new(
        DateTimeOffset.UnixEpoch, "10 echos ICMP",
        new[] { new PingResult("1.1.1.1", 10, 9, Enumerable.Repeat(22.0, 9).ToList()) },
        new[] { new DnsResult("cloudflare.com", true, 12, 2) });

    [Fact]
    public void Renders_targets_dns_and_method()
    {
        var html = NetworkReportWriter.Render(Diag(), Array.Empty<AuditFinding>());
        Assert.Contains("1.1.1.1", html);
        Assert.Contains("cloudflare.com", html);
        Assert.Contains("10 echos ICMP", html);
        Assert.StartsWith("<!DOCTYPE html>", html);
    }

    [Fact]
    public void Includes_bufferbloat_when_provided()
    {
        var bb = BufferbloatGrader.Grade(20, 200);
        var html = NetworkReportWriter.Render(Diag(), Array.Empty<AuditFinding>(), bb);
        Assert.Contains("Bufferbloat", html);
        Assert.Contains(bb.Grade.ToString(), html);
    }

    [Fact]
    public void Lists_findings()
    {
        var findings = NetworkAuditService.BuildFindings(new NetworkDiagnostics(
            DateTimeOffset.UnixEpoch, "m",
            new[] { new PingResult("8.8.8.8", 10, 0, new List<double>()) },
            Array.Empty<DnsResult>()));
        var html = NetworkReportWriter.Render(Diag(), findings);
        Assert.Contains("injoignable", html);
    }
}
