using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace PractiMed.Api.Controllers;

/// <summary>
/// A tiny, non-secret readiness probe for the Google button: whether the server has a client id
/// configured and where it looked. It never returns the id itself.
/// </summary>
[ApiController]
[Route("api/health")]
public class DiagnosticsController : ControllerBase
{
    [HttpGet("google")]
    [EnableRateLimiting("public-api")]
    [AllowAnonymous]
    public IActionResult Google(
        [FromServices] IConfiguration configuration,
        [FromServices] IWebHostEnvironment environment,
        [FromServices] PractiMed.Api.Services.GoogleIdTokenVerifier verifier)
    {
        var clientId = configuration["Google:ClientId"] ?? string.Empty;
        var contentRoot = environment.ContentRootPath;
        return Ok(new
        {
            configured = clientId.Length > 0,
            length = clientId.Length,
            verifierConfigured = verifier.IsConfigured,
            verifierLength = verifier.ClientIdLength,
            verifierFailure = verifier.LastFailure,
            environment = environment.EnvironmentName,
            configAtContentRoot = System.IO.File.Exists(Path.Combine(contentRoot, "appsettings.json")),
            settingsFiles = System.IO.Directory.Exists(contentRoot)
                ? System.IO.Directory.GetFiles(contentRoot, "appsettings*.json").Select(Path.GetFileName).ToArray()
                : Array.Empty<string>()
        });
    }
}
