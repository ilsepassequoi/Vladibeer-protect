using System;
using UltimatePcOptimizer.Core.Diagnostics;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class SignatureAcceptancePolicyTests
{
    private const string Subject = "CN=Kuroko Software";
    private const string Thumb = "A1B2C3D4E5F60718293A4B5C6D7E8F9001122334";

    private static ExpectedPublisher Policy(string? subject = Subject, params string[] thumbs)
        => new(subject, thumbs);

    [Fact]
    public void Valid_matching_publisher_and_thumbprint_is_accepted()
    {
        var a = SignatureAcceptancePolicy.Evaluate(
            new SignerIdentity(SignatureVerdict.Valid, Subject, Thumb), Policy(Subject, Thumb));
        Assert.True(a.Accepted);
        Assert.Null(a.Reason);
    }

    [Fact]
    public void Unsigned_is_rejected()
    {
        var a = SignatureAcceptancePolicy.Evaluate(
            new SignerIdentity(SignatureVerdict.Unsigned, null, null), Policy(Subject, Thumb));
        Assert.False(a.Accepted);
        Assert.Equal(SignatureRejectionReason.Unsigned, a.Reason);
    }

    [Fact]
    public void Invalid_signature_is_rejected_as_not_trusted()
    {
        var a = SignatureAcceptancePolicy.Evaluate(
            new SignerIdentity(SignatureVerdict.Invalid, Subject, Thumb), Policy(Subject, Thumb));
        Assert.False(a.Accepted);
        Assert.Equal(SignatureRejectionReason.NotTrusted, a.Reason);
    }

    [Fact]
    public void Valid_but_wrong_publisher_is_rejected()
    {
        var a = SignatureAcceptancePolicy.Evaluate(
            new SignerIdentity(SignatureVerdict.Valid, "CN=Someone Else", Thumb), Policy(Subject, Thumb));
        Assert.False(a.Accepted);
        Assert.Equal(SignatureRejectionReason.WrongPublisher, a.Reason);
    }

    [Fact]
    public void A_longer_subject_that_merely_contains_the_expected_is_rejected()
    {
        // Pas de correspondance par sous-chaîne : piège de sécurité classique.
        var a = SignatureAcceptancePolicy.Evaluate(
            new SignerIdentity(SignatureVerdict.Valid, "CN=Kuroko Software Evil", Thumb), Policy(Subject, Thumb));
        Assert.False(a.Accepted);
        Assert.Equal(SignatureRejectionReason.WrongPublisher, a.Reason);
    }

    [Fact]
    public void Valid_right_publisher_but_unpinned_certificate_is_rejected()
    {
        var a = SignatureAcceptancePolicy.Evaluate(
            new SignerIdentity(SignatureVerdict.Valid, Subject, "FFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFF"),
            Policy(Subject, Thumb));
        Assert.False(a.Accepted);
        Assert.Equal(SignatureRejectionReason.UnexpectedCertificate, a.Reason);
    }

    [Theory]
    [InlineData("a1b2c3d4e5f60718293a4b5c6d7e8f9001122334")]              // minuscules
    [InlineData("A1:B2:C3:D4:E5:F6:07:18:29:3A:4B:5C:6D:7E:8F:90:01:12:23:34")] // avec deux-points
    [InlineData(" A1 B2 C3 D4 E5 F6 07 18 29 3A 4B 5C 6D 7E 8F 90 01 12 23 34 ")] // avec espaces
    public void Thumbprint_matching_ignores_format(string reported)
    {
        var a = SignatureAcceptancePolicy.Evaluate(
            new SignerIdentity(SignatureVerdict.Valid, Subject, reported), Policy(Subject, Thumb));
        Assert.True(a.Accepted);
    }

    [Fact]
    public void Subject_match_is_case_insensitive_and_trimmed()
    {
        var a = SignatureAcceptancePolicy.Evaluate(
            new SignerIdentity(SignatureVerdict.Valid, "  cn=kuroko software ", null), Policy(Subject));
        Assert.True(a.Accepted);
    }

    [Fact]
    public void Thumbprint_only_policy_accepts_regardless_of_subject()
    {
        var a = SignatureAcceptancePolicy.Evaluate(
            new SignerIdentity(SignatureVerdict.Valid, "CN=Whatever", Thumb), Policy(subject: null, Thumb));
        Assert.True(a.Accepted);
    }

    [Fact]
    public void Empty_policy_throws()
        => Assert.Throws<ArgumentException>(() => SignatureAcceptancePolicy.Evaluate(
            new SignerIdentity(SignatureVerdict.Valid, Subject, Thumb), new ExpectedPublisher(null, Array.Empty<string>())));

    [Fact]
    public void Null_arguments_throw()
    {
        Assert.Throws<ArgumentNullException>(() => SignatureAcceptancePolicy.Evaluate(
            null!, Policy(Subject, Thumb)));
        Assert.Throws<ArgumentNullException>(() => SignatureAcceptancePolicy.Evaluate(
            new SignerIdentity(SignatureVerdict.Valid, Subject, Thumb), null!));
    }

    [Fact]
    public void Trust_is_checked_before_publisher_identity()
    {
        // Même avec un sujet/empreinte qui correspondraient, une signature non fiable est refusée pour NON-confiance.
        var a = SignatureAcceptancePolicy.Evaluate(
            new SignerIdentity(SignatureVerdict.Invalid, Subject, Thumb), Policy(Subject, Thumb));
        Assert.Equal(SignatureRejectionReason.NotTrusted, a.Reason);
    }
}
