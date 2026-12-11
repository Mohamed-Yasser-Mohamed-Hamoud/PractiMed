using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using PractiMed.Api.Services;

namespace PractiMed.Tests.Integration;

/// <summary>
/// The codes the application "mailed", so a test can type the same digits a person would. A real
/// mailbox is not part of the suite; this stands in for the person reading their email.
/// </summary>
public static class TestMailbox
{
    private static readonly ConcurrentDictionary<string, string> Codes = new(StringComparer.OrdinalIgnoreCase);

    public static void Remember(string email, string code) => Codes[email] = code;

    public static string? Last(string email) => Codes.TryGetValue(email, out var code) ? code : null;
}

/// <summary>Stands in for SMTP: keeps the code instead of sending it.</summary>
public sealed class CapturingEmailSender : IEmailSender
{
    public Task<bool> SendAsync(string to, string subject, string htmlBody, string textBody, CancellationToken ct = default)
    {
        var match = Regex.Match(textBody, @"(?<!\d)(\d{6})(?!\d)");
        if (match.Success)
        {
            TestMailbox.Remember(to, match.Groups[1].Value);
        }

        return Task.FromResult(true);
    }
}
