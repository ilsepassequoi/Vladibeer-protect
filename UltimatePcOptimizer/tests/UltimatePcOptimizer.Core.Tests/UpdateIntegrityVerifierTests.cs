using System;
using System.IO;
using System.Text;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class UpdateIntegrityVerifierTests
{
    // Known SHA-256 vectors.
    private const string EmptyHash = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";
    private const string AbcHash = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";

    private static byte[] Abc => Encoding.ASCII.GetBytes("abc");

    [Fact]
    public void Matches_known_vector_for_empty_input()
    {
        var r = UpdateIntegrityVerifier.Verify(Array.Empty<byte>(), EmptyHash);
        Assert.Equal(IntegrityStatus.Match, r.Status);
        Assert.True(r.IsVerified);
        Assert.Equal(EmptyHash, r.ComputedSha256);
    }

    [Fact]
    public void Matches_known_vector_for_abc()
        => Assert.Equal(IntegrityStatus.Match, UpdateIntegrityVerifier.Verify(Abc, AbcHash).Status);

    [Fact]
    public void Flags_mismatch_when_content_differs()
    {
        var r = UpdateIntegrityVerifier.Verify(Encoding.ASCII.GetBytes("abd"), AbcHash);
        Assert.Equal(IntegrityStatus.Mismatch, r.Status);
        Assert.False(r.IsVerified);
    }

    [Theory]
    [InlineData("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD")] // uppercase
    [InlineData("  ba7816bf 8f01cfea 414140de 5dae2223 b00361a3 96177a9c b410ff61 f20015ad  ")] // spaces
    [InlineData("sha256:ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad")] // prefix
    public void Normalizes_expected_hash_forms(string expected)
        => Assert.Equal(IntegrityStatus.Match, UpdateIntegrityVerifier.Verify(Abc, expected).Status);

    [Theory]
    [InlineData("deadbeef")]                 // too short
    [InlineData("")]                          // empty
    [InlineData("   ")]                        // whitespace only
    [InlineData("zz7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad")] // non-hex
    public void Rejects_invalid_expected_hash(string expected)
        => Assert.Equal(IntegrityStatus.InvalidExpectedHash, UpdateIntegrityVerifier.Verify(Abc, expected).Status);

    [Fact]
    public void Stream_overload_agrees_with_byte_overload()
    {
        using var ms = new MemoryStream(Abc);
        Assert.Equal(IntegrityStatus.Match, UpdateIntegrityVerifier.Verify(ms, AbcHash).Status);
    }

    [Fact]
    public void ComputeSha256Hex_returns_lowercase_hex()
    {
        using var ms = new MemoryStream(Abc);
        Assert.Equal(AbcHash, UpdateIntegrityVerifier.ComputeSha256Hex(ms));
    }

    [Fact]
    public void Null_content_throws()
        => Assert.Throws<ArgumentNullException>(() => UpdateIntegrityVerifier.Verify((byte[])null!, EmptyHash));
}
