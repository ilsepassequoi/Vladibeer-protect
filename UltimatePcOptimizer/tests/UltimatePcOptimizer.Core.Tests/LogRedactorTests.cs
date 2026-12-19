using UltimatePcOptimizer.Core.Logging;
using Xunit;

namespace UltimatePcOptimizer.Core.Tests;

public class LogRedactorTests
{
    [Fact]
    public void Empty_or_null_is_safe()
    {
        Assert.Equal("", LogRedactor.Redact(null));
        Assert.Equal("", LogRedactor.Redact(""));
    }

    [Theory]
    [InlineData(@"C:\Users\kuroko\AppData\Local\Temp", @"C:\Users\***\AppData\Local\Temp")]
    [InlineData(@"D:\Users\Jean Dupont\Documents", @"D:\Users\***\Documents")]
    [InlineData(@"C:/Users/kuroko/games", @"C:/Users/***/games")]      // forward slashes
    [InlineData(@"C:\Users\kuroko", @"C:\Users\***")]                  // bare profile root
    public void Redacts_the_user_name_segment_but_keeps_the_path(string input, string expected)
    {
        Assert.Equal(expected, LogRedactor.Redact(input));
    }

    [Fact]
    public void Keeps_registry_paths_intact()
    {
        const string reg = @"HKCU\Software\Microsoft\Windows\CurrentVersion applied value=1";
        Assert.Equal(reg, LogRedactor.Redact(reg));
    }

    [Theory]
    [InlineData("password=hunter2", "password=***")]
    [InlineData("pwd: s3cr3t", "pwd: ***")]
    [InlineData("token=abc.def.ghi", "token=***")]
    [InlineData("api_key = ABC123", "api_key = ***")]
    [InlineData("ApiKey:XYZ", "ApiKey:***")]
    public void Redacts_credential_values(string input, string expected)
    {
        Assert.Equal(expected, LogRedactor.Redact(input));
    }

    [Fact]
    public void Redacts_bearer_tokens()
    {
        Assert.Equal("Authorization: Bearer ***",
            LogRedactor.Redact("Authorization: Bearer eyJhbGciOiJIUzI1"));
    }

    [Fact]
    public void Does_not_redact_a_plural_word_that_merely_contains_token()
    {
        // "tokens=5" is a count, not a credential: it has no value directly after "token".
        Assert.Equal("tokens=5", LogRedactor.Redact("tokens=5"));
    }

    [Fact]
    public void Redacts_several_secrets_in_one_line()
    {
        const string line = @"échec écriture C:\Users\kuroko\AppData avec token=abc et password=xyz";
        var red = LogRedactor.Redact(line);

        Assert.Contains(@"C:\Users\***\AppData", red);
        Assert.Contains("token=***", red);
        Assert.Contains("password=***", red);
        Assert.DoesNotContain("kuroko", red);
        Assert.DoesNotContain("abc", red);
        Assert.DoesNotContain("xyz", red);
    }
}
