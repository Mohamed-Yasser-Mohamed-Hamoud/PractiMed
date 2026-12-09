using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PractiMed.Api.Data;
using PractiMed.Api.DTOs;
using PractiMed.Api.Middleware;
using PractiMed.Api.Services;

var builder = WebApplication.CreateBuilder(args);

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
app.UseAuthorization();
app.MapControllers();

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
