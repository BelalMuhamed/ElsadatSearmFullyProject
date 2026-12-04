using Application.Common;
using Xunit;

namespace Application.UnitTests.Common;

/// <summary>The temporary password's shape (contract M1 §2.3): <c>Ul-ddll-ddUl</c>, no look-alike characters.</summary>
public class TemporaryPasswordTests
{
    private static readonly IReadOnlyList<string> Samples = Enumerable.Range(0, 500).Select(_ => TemporaryPassword.Generate()).ToList();

    [Fact]
    public void Every_password_has_the_shape()
    {
        foreach (var password in Samples)
        {
            Assert.Equal(TemporaryPassword.Length, password.Length);
            Assert.Matches("^[A-Z][a-z]-[0-9]{2}[a-z]{2}-[0-9]{2}[A-Z][a-z]$", password);
        }
    }

    [Fact]
    public void Look_alike_characters_never_appear()
    {
        foreach (var password in Samples)
        {
            Assert.All(password, c => Assert.True(TemporaryPassword.IsInAlphabet(c), $"'{c}' in {password}"));
            Assert.DoesNotContain(password, c => "0Oo1lI".Contains(c));
        }
    }

    [Fact]
    public void Passwords_differ()
        => Assert.Equal(Samples.Count, Samples.Distinct(StringComparer.Ordinal).Count());
}
