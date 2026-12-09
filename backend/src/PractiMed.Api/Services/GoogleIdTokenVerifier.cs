using System.Text.Json;

namespace PractiMed.Api.Services;

/// <summary>What Google says about the person behind an ID token.</summary>
public sealed record GoogleIdentity(string Email, string FullName);

/// <summary>
/// Checks a Google ID token against Google's own verification endpoint and answers only when the
/// token was issued for this site, is still valid, and carries a verified email. Nothing is trusted
/// from the browser: the token is verified on the server, every time.
/// </summary>
public sealed class GoogleIdTokenVerifier
{
    private const string TokenInfoUrl = "https://oauth2.googleapis.com/tokeninfo?id_token=";

    private readonly IHttpClientFactory _http;
    private readonly ILogger<GoogleIdTokenVerifier> _log;
    private readonly string _clientId;

    public GoogleIdTokenVerifier(IHttpClientFactory http, IConfiguration configuration, ILogger<GoogleIdTokenVerifier> log)
    {
        _http = http;
        _log = log;
        _clientId = configuration["Google:ClientId"] ?? string.Empty;
    }

    /// <summary>True when a client id is configured; without one Google sign-in stays off.</summary>
    public bool IsConfigured => !string.IsNullOrWhiteSpace(_clientId);

    /// <summary>Length of the configured client id, for a non-secret readiness check.</summary>
    public int ClientIdLength => _clientId.Length;

    /// <summary>The last reason a token was refused, for the visible failure note.</summary>
    public string LastFailure { get; private set; } = string.Empty;

    public async Task<GoogleIdentity?> VerifyAsync(string? idToken, CancellationToken ct)
    {
        if (!IsConfigured || string.IsNullOrWhiteSpace(idToken))
        {
            return null;
        }

        try
        {
            var client = _http.CreateClient(nameof(GoogleIdTokenVerifier));
            using var response = await client.GetAsync(TokenInfoUrl + Uri.EscapeDataString(idToken), ct);
            if (!response.IsSuccessStatusCode)
            {
                LastFailure = $"http:{(int)response.StatusCode}";
                _log.LogWarning("Google rejected an ID token with status {Status}.", (int)response.StatusCode);
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var root = document.RootElement;

            string? Text(string name) => root.TryGetProperty(name, out var value)
                ? value.ValueKind switch
                {
                    JsonValueKind.String => value.GetString(),
                    JsonValueKind.True => "true",
                    JsonValueKind.False => "false",
                    _ => null
                }
                : null;

            var audience = Text("aud");
            var issuer = Text("iss");
            var email = Text("email");
            var emailVerified = Text("email_verified");

            if (!string.Equals(audience, _clientId, StringComparison.Ordinal))
            {
                LastFailure = $"aud:{audience}";
                _log.LogWarning("A Google ID token was issued for a different client id.");
                return null;
            }

            if (issuer is not ("accounts.google.com" or "https://accounts.google.com"))
            {
                LastFailure = $"iss:{issuer}";
                _log.LogWarning("A Google ID token came from an unexpected issuer.");
                return null;
            }

            if (!string.Equals(emailVerified, "true", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(email))
            {
                LastFailure = $"email:{emailVerified}";
                _log.LogWarning("A Google ID token did not carry a verified email.");
                return null;
            }

            var name = Text("name");
            return new GoogleIdentity(email.Trim().ToLowerInvariant(), string.IsNullOrWhiteSpace(name) ? email : name!.Trim());
        }
        catch (Exception ex)
        {
            LastFailure = $"ex:{ex.GetType().Name}";
            _log.LogWarning(ex, "Could not verify a Google ID token.");
            return null;
        }
    }
}
