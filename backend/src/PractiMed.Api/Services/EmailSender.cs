using System.Net;
using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Options;

namespace PractiMed.Api.Services;

/// <summary>
/// Where the site sends mail from. The values live in the host's appsettings.json, never in the
/// repository: the account belongs to the platform owner, not to the code.
/// </summary>
public sealed class EmailOptions
{
    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string From { get; set; } = string.Empty;
    public string DisplayName { get; set; } = "PractiMed";
    public string? ReplyTo { get; set; }
    public bool Enabled { get; set; } = true;

    public bool IsConfigured =>
        Enabled &&
        !string.IsNullOrWhiteSpace(Host) &&
        !string.IsNullOrWhiteSpace(From) &&
        !string.IsNullOrWhiteSpace(Username) &&
        !string.IsNullOrWhiteSpace(Password);
}

public interface IEmailSender
{
    /// <summary>True when the message was handed to the mail server. Never throws.</summary>
    Task<bool> SendAsync(string to, string subject, string htmlBody, string textBody, CancellationToken ct = default);
}

/// <summary>
/// Sends through an ordinary SMTP account with STARTTLS. A failure is logged and reported as false:
/// a registration that cannot send its code still leaves the account pending, with a resend button.
/// </summary>
public sealed class SmtpEmailSender : IEmailSender
{
    private readonly EmailOptions _options;
    private readonly ILogger<SmtpEmailSender> _log;

    public SmtpEmailSender(IOptions<EmailOptions> options, ILogger<SmtpEmailSender> log)
    {
        _options = options.Value;
        _log = log;
    }

    public async Task<bool> SendAsync(string to, string subject, string htmlBody, string textBody, CancellationToken ct = default)
    {
        if (!_options.IsConfigured)
        {
            _log.LogWarning("Mail is not configured on this host; the message to {Recipient} was not sent.", Mask(to));
            return false;
        }

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(_options.From, _options.DisplayName, Encoding.UTF8),
                Subject = subject,
                SubjectEncoding = Encoding.UTF8,
                Body = htmlBody,
                BodyEncoding = Encoding.UTF8,
                IsBodyHtml = true
            };
            message.To.Add(new MailAddress(to));

            if (!string.IsNullOrWhiteSpace(_options.ReplyTo))
            {
                message.ReplyToList.Add(new MailAddress(_options.ReplyTo));
            }

            // A plain-text twin: some mail clients show it instead of the HTML, and it helps inbox placement.
            var textView = AlternateView.CreateAlternateViewFromString(textBody, Encoding.UTF8, "text/plain");
            var htmlView = AlternateView.CreateAlternateViewFromString(htmlBody, Encoding.UTF8, "text/html");
            message.AlternateViews.Add(textView);
            message.AlternateViews.Add(htmlView);

            using var client = new SmtpClient(_options.Host, _options.Port)
            {
                EnableSsl = true,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(_options.Username, _options.Password),
                Timeout = 20000
            };

            await client.SendMailAsync(message, ct);
            _log.LogInformation("Sent \"{Subject}\" to {Recipient}.", subject, Mask(to));
            return true;
        }
        catch (Exception ex)
        {
            // The code stays valid and the page offers a resend, so a mail failure is not a dead end.
            _log.LogError(ex, "Sending \"{Subject}\" to {Recipient} failed.", subject, Mask(to));
            return false;
        }
    }

    /// <summary>An address for the log without the full mailbox in it.</summary>
    private static string Mask(string address)
    {
        var at = address.IndexOf('@', StringComparison.Ordinal);
        if (at <= 1)
        {
            return "***";
        }

        return address[..1] + "***" + address[at..];
    }
}
