using System.Threading.RateLimiting;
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
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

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
        options.UseInMemoryDatabase("PractiMedDev");
    }
    else
    {
        options.UseSqlServer(connectionString!);
    }
});

builder.Services.AddScoped<ICatalogService, CatalogService>();

// A public, read-only API on a small hosting plan: cap each client so one visitor (or one script)
// cannot use up the pool. Limits are configuration-driven so tests can exercise the rejection path.
var permitLimit = builder.Configuration.GetValue("RateLimiting:PermitLimit", 120);
var windowSeconds = builder.Configuration.GetValue("RateLimiting:WindowSeconds", 60);

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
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
    headers["Content-Security-Policy"] =
        "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; " +
        "font-src 'self' https://fonts.gstatic.com data:; img-src 'self' data:; connect-src 'self'; " +
        "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
    headers.Remove("Server");

    if (context.Request.IsHttps)
    {
        headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
    }

    await next();
});

// Single-site hosting: the Angular production build lives in wwwroot and is served by this app.
app.UseDefaultFiles();
app.UseStaticFiles();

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
app.UseAuthorization();
app.MapControllers().RequireRateLimiting("public-api");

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

    context.Response.ContentType = "text/html; charset=utf-8";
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

/// <summary>Exposed so integration tests can host the real application with WebApplicationFactory.</summary>
public partial class Program;
