using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace PractiMed.Api.Services;

/// <summary>
/// The six-digit code that proves an email address is real. Only its hash is stored, so a copy of the
/// database does not hand anyone a working code.
/// </summary>
public static class VerificationCodes
{
    public const int Digits = 6;
    public const int LifetimeMinutes = 15;
    public const int MaxAttempts = 10;
    public const int ResendCooldownSeconds = 60;

    /// <summary>A fresh code, uniformly random, with no leading zero lost.</summary>
    public static string Create() =>
        RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D" + Digits, CultureInfo.InvariantCulture);

    /// <summary>The stored form: the code bound to the account it was issued for.</summary>
    public static string Hash(int userId, string code) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{userId}:{code}")));

    /// <summary>A code bound to the account and to what it is for, so one code cannot open another door.</summary>
    public static string HashFor(int userId, string purpose, string code) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{userId}:{purpose}:{code}")));

    public static bool MatchesFor(int userId, string purpose, string? storedHash, string code)
    {
        if (string.IsNullOrEmpty(storedHash))
        {
            return false;
        }

        var candidate = Encoding.UTF8.GetBytes(HashFor(userId, purpose, code));
        var stored = Encoding.UTF8.GetBytes(storedHash);
        return stored.Length == candidate.Length && CryptographicOperations.FixedTimeEquals(stored, candidate);
    }

    /// <summary>Constant-time comparison, so a wrong code cannot be narrowed down by timing.</summary>
    public static bool Matches(int userId, string? storedHash, string code)
    {
        if (string.IsNullOrEmpty(storedHash))
        {
            return false;
        }

        var candidate = Encoding.UTF8.GetBytes(Hash(userId, code));
        var stored = Encoding.UTF8.GetBytes(storedHash);
        return stored.Length == candidate.Length && CryptographicOperations.FixedTimeEquals(stored, candidate);
    }

    /// <summary>Six Arabic-Indic digits are what a phone keyboard may send; the code is Latin digits.</summary>
    public static string Normalize(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(code.Length);
        foreach (var ch in code.Trim())
        {
            if (ch is >= '\u0660' and <= '\u0669')
            {
                builder.Append((char)('0' + (ch - '\u0660')));
            }
            else if (ch is >= '\u06F0' and <= '\u06F9')
            {
                builder.Append((char)('0' + (ch - '\u06F0')));
            }
            else if (!char.IsWhiteSpace(ch) && ch != '-')
            {
                builder.Append(ch);
            }
        }

        return builder.ToString();
    }
}
