using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using PractiMed.Api.Entities;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Middleware;
using PractiMed.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// The hosting front end terminates TLS and forwards the client address; without this every request
// would look like it came from the proxy, which would make a per-client rate limit useless.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// Do not advertise the server software.
builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
    // One image plus multipart framing. The per-image cap is enforced again in the upload endpoint.
    options.Limits.MaxRequestBodySize = PractiMed.Api.Services.Images.ImageRules.MaxBytesPerImage + 1024 * 1024;
});

// Development/testing aid: run the full stack without a SQL Server instance.
// It is refused in Production so a hosted deployment can never fall back to an in-memory store.
var useInMemoryDatabase = builder.Configuration.GetValue<bool>("UseInMemoryDatabase");
if (useInMemoryDatabase && builder.Environment.IsProduction())
{
    throw new InvalidOperationException(
        "UseInMemoryDatabase is a development and testing aid and cannot be enabled in Production.");
}

var connectionString = useInMemoryDatabase
    ? null
    : builder.Configuration.GetConnectionString("DefaultConnection");

// A deploy can land before the database is reachable. The site must still start and serve the
// Angular shell so the failure is diagnosable in the log instead of a crash loop; data calls then
// answer with the normal JSON 500 until ConnectionStrings__DefaultConnection is set in the panel.
var connectionStringMissing = !useInMemoryDatabase && string.IsNullOrWhiteSpace(connectionString);
if (connectionStringMissing)
{
    connectionString = "Server=(localdb)\\practimed-not-configured;Database=PractiMed;Connect Timeout=2;";
}

builder.Services.AddDbContext<PractiMedDbContext>(options =>
{
    if (useInMemoryDatabase)
    {
        // The name is configurable so each test factory gets its own store; two suites sharing one
        // in-memory database leak rows into each other's exact-count assertions.
        options.UseInMemoryDatabase(builder.Configuration.GetValue<string>("InMemoryDatabaseName") ?? "PractiMedDev");
    }
    else
    {
        options.UseSqlServer(connectionString!);
    }
});

// Provider sessions must outlive an app-pool recycle. The data protection key ring lives outside the
// deployed content root, beside the uploads folder and resolved the same way, so a restart or a deploy
// no longer signs every provider out. If that folder cannot be written the app still starts, on
// ephemeral keys, and says so in the log rather than dying: the same treatment as the upload probe.
var keysPathSetting = builder.Configuration["DataProtection:KeysPath"];
if (string.IsNullOrWhiteSpace(keysPathSetting))
{
    keysPathSetting = Path.Combine("..", "private", "keys");
}

var keysPath = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, keysPathSetting));
string? keysError = null;
try
{
    Directory.CreateDirectory(keysPath);
    var probePath = Path.Combine(keysPath, $"probe-{Guid.NewGuid():N}.tmp");
    File.WriteAllText(probePath, "probe");
    File.Delete(probePath);
}
catch (Exception ex)
{
    keysError = $"{ex.GetType().Name}: {ex.Message}";
}

var dataProtection = builder.Services.AddDataProtection().SetApplicationName("PractiMed");
if (keysError is null)
{
    dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));
}

// Cookie authentication for the provider portal. The public site stays anonymous: no cookie is
// issued until someone signs in, and no public endpoint ever asks for one.
var secureCookies = builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing")
    ? CookieSecurePolicy.SameAsRequest   // local http, and the test host, have no TLS
    : CookieSecurePolicy.Always;

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.Name = "practimed.csrf";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = secureCookies;
});

builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

// Verifies Google ID tokens server-side; the browser never decides who someone is.
builder.Services.AddHttpClient();
builder.Services.AddSingleton<PractiMed.Api.Services.GoogleIdTokenVerifier>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "practimed.provider";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = secureCookies;
        options.Cookie.Path = "/";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;

        // The portal is a set of API calls: answer with JSON instead of redirecting to a login page.
        options.Events.OnRedirectToLogin = context => WriteAuthFailure(context, StatusCodes.Status401Unauthorized);
        options.Events.OnRedirectToAccessDenied = context => WriteAuthFailure(context, StatusCodes.Status403Forbidden);

        // A cookie stops working when the password changes or the account is deactivated.
        options.Events.OnValidatePrincipal = async context =>
        {
            var stamp = context.Principal?.FindFirst("sstamp")?.Value;
            var idText = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(idText, out var userId))
            {
                context.RejectPrincipal();
                return;
            }

            var db = context.HttpContext.RequestServices.GetRequiredService<PractiMedDbContext>();
            var current = await db.Users.AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new { u.SecurityStamp, u.IsActive })
                .FirstOrDefaultAsync();

            if (current is null || !current.IsActive || !string.Equals(current.SecurityStamp, stamp, StringComparison.Ordinal))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ProviderOnly", policy => policy
        .RequireAuthenticatedUser()
        .RequireRole("Provider"));

    // The admin panel sits behind the same cookie scheme but a different role set. A provider session
    // never satisfies these, so a hand-built HTTP request to /api/admin gets 403/404, not data.
    options.AddPolicy("AdminOnly", policy => policy
        .RequireAuthenticatedUser()
        .RequireRole("Admin", "SuperAdmin"));

    options.AddPolicy("SuperAdminOnly", policy => policy
        .RequireAuthenticatedUser()
        .RequireRole("SuperAdmin"));
    options.AddPolicy("StudentOnly", policy => policy
        .RequireAuthenticatedUser()
        .RequireRole("Student"));

    // Comments are open to every signed-in account, whichever kind it is.
    options.AddPolicy("SignedIn", policy => policy.RequireAuthenticatedUser());
});

builder.Services.AddMemoryCache();
builder.Services.AddScoped<ICatalogService, CatalogService>();

// Mail: the account lives in the host's appsettings.json (Email:Host/Username/Password). The site
// sends the sign-up code through it; when it is not configured the code path reports the failure
// instead of pretending the message went out.
builder.Services.Configure<PractiMed.Api.Services.EmailOptions>(builder.Configuration.GetSection("Email"));
builder.Services.AddSingleton<PractiMed.Api.Services.IEmailSender, PractiMed.Api.Services.SmtpEmailSender>();
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();
builder.Services.AddScoped<PractiMed.Api.Services.PaymentSettingsService>();

// Image storage: filesystem by default (a folder outside the deployed content root), database as the
// fallback the host switches to with Uploads:Store=Database, no rebuild needed.
builder.Services.AddSingleton<PractiMed.Api.Services.Images.ImageStoreStatus>();
builder.Services.AddScoped<PractiMed.Api.Services.Images.FileSystemImageStore>();
builder.Services.AddScoped<PractiMed.Api.Services.Images.DatabaseImageStore>();
builder.Services.AddScoped<PractiMed.Api.Services.Images.IProviderImageStore>(sp =>
    string.Equals(sp.GetRequiredService<IConfiguration>()["Uploads:Store"], "Database", StringComparison.OrdinalIgnoreCase)
        ? sp.GetRequiredService<PractiMed.Api.Services.Images.DatabaseImageStore>()
        : sp.GetRequiredService<PractiMed.Api.Services.Images.FileSystemImageStore>());
builder.Services.AddHostedService<PractiMed.Api.Services.Images.ImageStoreProbeHostedService>();
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = PractiMed.Api.Services.Images.ImageRules.MaxBytesPerImage + 1024 * 1024;
});

// A public, read-only API on a small hosting plan: cap each client so one visitor (or one script)
// cannot use up the pool. Limits are configuration-driven so tests can exercise the rejection path.
var permitLimit = builder.Configuration.GetValue("RateLimiting:PermitLimit", 120);
var windowSeconds = builder.Configuration.GetValue("RateLimiting:WindowSeconds", 60);
var authPermitLimit = builder.Configuration.GetValue("RateLimiting:AuthPermitLimit", 5);

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("provider-auth", context =>
    {
        // Registration and sign-in: a handful of attempts a minute is plenty, and a password
        // guessing run gets nowhere.
        var client = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter("auth:" + client, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = authPermitLimit,
            Window = TimeSpan.FromSeconds(60),
            QueueLimit = 0,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst
        });
    });

    options.AddPolicy("public-api", context =>
    {
        var client = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(client, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = TimeSpan.FromSeconds(windowSeconds),
            QueueLimit = 0,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst
        });
    });

    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();
        }

        await context.HttpContext.Response.WriteAsJsonAsync(
            new ApiErrorResponse(
                StatusCodes.Status429TooManyRequests,
                "Too Many Requests",
                "عدد الطلبات كبير في وقت قصير. انتظر لحظة ثم أعد المحاولة."),
            token);
    };
});

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(kvp => kvp.Value?.Errors.Count > 0)
                .ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage).ToArray()
                );

            var payload = new ApiErrorResponse(
                StatusCodes.Status400BadRequest,
                "Validation Failed",
                "يوجد خطأ في معايير الطلب المرسلة.",
                errors
            );

            return new BadRequestObjectResult(payload);
        };
    });

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:4200"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularDev", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "PractiMed API",
        Version = "v1",
        Description = "Public discovery REST API for PractiMed Egypt (Phase 1 MVP — No pricing or payments)."
    });
});

var app = builder.Build();

// One line, always, so the hosting panel shows where the key ring is and whether it survived.
if (keysError is null)
{
    app.Logger.LogInformation("Data protection keys: {KeysPath}", keysPath);
}
else
{
    app.Logger.LogError(
        "Data protection keys could not be stored at {KeysPath} ({KeysError}); running on ephemeral keys, so every provider session ends when the app restarts.",
        keysPath,
        keysError);
}

if (connectionStringMissing)
{
    app.Logger.LogError(
        "ConnectionStrings__DefaultConnection is not set. The Angular site will be served, but every API call that needs data will fail until the connection string is configured in the hosting panel.");
}

app.UseForwardedHeaders();

// Security headers for every response, static files included. The CSP allows inline script and style
// because the Angular build emits one small inline script and injects component styles inline.
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["X-Frame-Options"] = "DENY";
    headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";
    // accounts.google.com is the Google sign-in button: its script, the frame it draws the button
    // in, the request that fetches the button, and the form the redirect mode posts. Without these
    // a real browser refuses the script and the sign-in page loses its Google option.
    headers["Content-Security-Policy"] =
        "default-src 'self'; " +
        "script-src 'self' 'unsafe-inline' https://accounts.google.com; " +
        "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com https://accounts.google.com; " +
        "font-src 'self' https://fonts.gstatic.com data:; " +
        "img-src 'self' data: https://*.gstatic.com https://*.googleusercontent.com; " +
        "connect-src 'self' https://accounts.google.com; " +
        "frame-src https://accounts.google.com; " +
        "object-src 'none'; base-uri 'self'; form-action 'self' https://accounts.google.com; frame-ancestors 'none'";
    headers.Remove("Server");

    if (context.Request.IsHttps)
    {
        headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
    }

    await next();
});

// Single-site hosting: the Angular production build lives in wwwroot and is served by this app.
// Build output carries a content hash in its name, so it can be cached forever; the photos and the
// icons change only with a deploy, so a week; everything else is revalidated.
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context =>
    {
        var name = context.File.Name;
        var cacheControl = name switch
        {
            _ when System.Text.RegularExpressions.Regex.IsMatch(name, @"-[A-Za-z0-9_-]{8}\.(js|css)$") =>
                "public, max-age=31536000, immutable",
            _ when name.EndsWith(".jpg") || name.EndsWith(".jpeg") || name.EndsWith(".png")
                || name.EndsWith(".webp") || name.EndsWith(".svg") || name.EndsWith(".ico") =>
                "public, max-age=604800",
            _ => "no-cache"
        };

        context.Context.Response.Headers.CacheControl = cacheControl;
    }
});

app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "PractiMed API v1");
        c.RoutePrefix = "swagger";
    });
}

app.UseCors("AngularDev");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
// Rate limiting is declared on the controllers themselves (see [EnableRateLimiting] on each
// controller). A global RequireRateLimiting here would add its metadata after the controllers'
// own attributes, and the limiter uses the last policy metadata it finds, so it silently
// replaced the strict sign-in policy with the public one.
app.MapControllers();

// Liveness for the hosting panel and any uptime monitor: 200 when the process is up and the
// database answers, 503 when it does not. Deliberately outside /api so it is not confused with the
// public API surface, and it never touches a table: CanConnect only opens a connection.
app.MapGet("/health", async (PractiMedDbContext db, ILogger<Program> log, CancellationToken ct) =>
{
    var databaseOk = false;
    try
    {
        databaseOk = await db.Database.CanConnectAsync(ct);
    }
    catch (Exception ex)
    {
        log.LogWarning(ex, "Health check could not reach the database.");
    }

    var body = new
    {
        status = databaseOk ? "ok" : "degraded",
        database = databaseOk,
        utc = DateTime.UtcNow
    };

    return Results.Json(body, statusCode: databaseOk ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
});

// Unknown /api routes must answer with the API error shape, never with index.html.
// Any other unmatched path is a client-side route and gets the Angular shell.
app.MapFallback(async context =>
{
    if (context.Request.Path.StartsWithSegments("/api"))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        await context.Response.WriteAsJsonAsync(new ApiErrorResponse(
            StatusCodes.Status404NotFound,
            "Not Found",
            "المسار المطلوب غير موجود في واجهة البرمجة."));
        return;
    }

    // A client route the Angular app owns is a normal page; anything else is a real 404. The shell is
    // served either way so the Arabic 404 page renders, but the status is the one a crawler and a
    // monitor expect. /api is handled above and never reaches this branch.
    context.Response.StatusCode = IsClientRoute(context.Request.Path)
        ? StatusCodes.Status200OK
        : StatusCodes.Status404NotFound;
    context.Response.ContentType = "text/html; charset=utf-8";
    context.Response.Headers.CacheControl = "no-cache";
    await context.Response.SendFileAsync(Path.Combine(app.Environment.WebRootPath, "index.html"));
});

// Ensure database is migrated and development seed data is applied
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PractiMedDbContext>();
    if (useInMemoryDatabase)
    {
        await db.Database.EnsureCreatedAsync();
        await DbInitializer.SeedAsync(db);
        // Demo data is a convenience for local screenshots; it must never stop the app from starting.
        try
        {
            await PractiMed.Api.Services.DemoSeed.ApplyAsync(db, app.Configuration, app.Logger);
        }
        catch (Exception ex)
        {
            app.Logger.LogWarning(ex, "DemoSeed failed; continuing without demo data.");
        }
    }
    else if (app.Environment.IsDevelopment())
    {
        await db.Database.MigrateAsync();
        await DbInitializer.SeedAsync(db);
    }
    else if (!string.Equals(app.Configuration["Seed:OnStartup"], "false", StringComparison.OrdinalIgnoreCase))
    {
        // Production: the schema is applied from the hosting panel with practimed-schema.sql,
        // never by the app. Seed only when the database is reachable and still empty, so a hosted
        // demo has data and no existing row is ever overwritten. Seed:OnStartup=false disables it.
        try
        {
            if (await db.Database.CanConnectAsync() && !await db.Roles.AnyAsync())
            {
                await DbInitializer.SeedAsync(db);
                app.Logger.LogInformation("Database was empty: applied the demo data set.");
            }
        }
        catch (Exception ex)
        {
            app.Logger.LogError(ex, "Skipped demo seeding. Apply practimed-schema.sql in the hosting panel first, then restart the site.");
        }
    }
}

app.Run();

/// <summary>Answers an authentication failure the way the rest of the API answers: Arabic JSON.</summary>
static Task WriteAuthFailure(RedirectContext<CookieAuthenticationOptions> context, int statusCode)
{
    context.Response.StatusCode = statusCode;
    return context.Response.WriteAsJsonAsync(new ApiErrorResponse(
        statusCode,
        statusCode == StatusCodes.Status401Unauthorized ? "Unauthorized" : "Forbidden",
        statusCode == StatusCodes.Status401Unauthorized
            ? "يجب تسجيل الدخول للوصول إلى هذه الصفحة."
            : "ليس لديك صلاحية للوصول إلى هذه الصفحة."));
}

/// <summary>The routes the Angular router owns; everything else is a genuine 404.</summary>
static bool IsClientRoute(PathString path)
{
    if (!path.HasValue || path == "/")
    {
        return true;
    }

    var value = path.Value!.TrimEnd('/');

    return value is "/search" or "/facilities" or "/equipment" or "/training" or "/provider"
        or "/admin" or "/articles"
        or "/student"
        || value.StartsWith("/facilities/", StringComparison.Ordinal)
        || value.StartsWith("/equipment/", StringComparison.Ordinal)
        || value.StartsWith("/training/", StringComparison.Ordinal)
        || value.StartsWith("/provider/", StringComparison.Ordinal)
        || value.StartsWith("/admin/", StringComparison.Ordinal)
        || value.StartsWith("/articles/", StringComparison.Ordinal)
        || value.StartsWith("/student/", StringComparison.Ordinal)
        || value.StartsWith("/students/", StringComparison.Ordinal);
}

/// <summary>Exposed so integration tests can host the real application with WebApplicationFactory.</summary>
public partial class Program;
