using System.Security.Cryptography;

namespace Application.Common;

/// <summary>
/// The one-time password an administrator reads out to a user (contract M1 §2.3, D66): 12 characters
/// shaped like <c>Sd-74kq-29Wn</c> — upper, lower, digits and two dashes, so it passes the password
/// rules — drawn with <see cref="RandomNumberGenerator"/>. Characters that are easy to mix up when read
/// aloud or copied by hand (<c>0 O o 1 l I</c>) are never used.
/// </summary>
public static class TemporaryPassword
{
    /// <summary>The length, dashes included.</summary>
    public const int Length = 12;

    private const string Upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string Lower = "abcdefghijkmnpqrstuvwxyz";
    private const string Digits = "23456789";

    /// <summary>Where each character comes from: <c>Ul-ddll-ddUl</c>.</summary>
    private static readonly string?[] Shape =
        [Upper, Lower, null, Digits, Digits, Lower, Lower, null, Digits, Digits, Upper, Lower];

    /// <summary>A new password; never logged or stored in clear.</summary>
    public static string Generate() =>
        string.Create(Length, 0, static (span, _) =>
        {
            for (var i = 0; i < span.Length; i++)
                span[i] = Shape[i] is { } set ? set[RandomNumberGenerator.GetInt32(set.Length)] : '-';
        });

    /// <summary>The characters a password may contain (for tests).</summary>
    public static bool IsInAlphabet(char c) => c == '-' || Upper.Contains(c) || Lower.Contains(c) || Digits.Contains(c);
}
