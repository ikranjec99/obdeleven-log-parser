using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using OBDelevenLogParser.Api.Endpoints;
using OBDelevenLogParser.Api.Storage;

var builder = WebApplication.CreateBuilder(args);

// Storage selection: defaults to in-memory (zero-config); set Storage:Provider
// to Sqlite (appsettings, or the Storage__Provider env var in Docker) for logs
// that survive restarts.
string? databasePath = null;
if (builder.Configuration.GetValue("Storage:Provider", StorageProvider.InMemory) == StorageProvider.Sqlite)
{
    databasePath = builder.Configuration.GetValue("Storage:SqlitePath", "data/logs.db");
    builder.Services.AddSingleton<ILogRepository>(_ => new SqliteLogRepository(databasePath));
}
else
{
    builder.Services.AddSingleton<ILogRepository, InMemoryLogRepository>();
}

// OpenAPI document generated from the Minimal API endpoints (.NET 10 built-in).
builder.Services.AddOpenApi();

// Health checks: "self" is healthy whenever the process serves requests; on
// SQLite a second probe runs a trivial query against the database, so /health
// reports 503 when the storage itself is broken, not just the process.
builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy());
if (databasePath is not null)
{
    builder.Services.AddHealthChecks().AddCheck("sqlite", () =>
    {
        try
        {
            using var connection = new SqliteConnection($"Data Source={databasePath}");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT 1";
            command.ExecuteScalar();
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("SQLite probe failed.", ex);
        }
    });
}

// Gzip responses for clients that advertise support — the OpenAPI document and
// timeline payloads are the bulky ones.
builder.Services.AddResponseCompression(options => options.EnableForHttps = true);

// Stored logs are immutable, so the two read-by-id endpoints are cached briefly
// under the "short" policy. The cache is deliberately short-lived: it only
// absorbs bursts, never staleness.
builder.Services.AddOutputCache(options =>
    options.AddPolicy("short", policy => policy.Expire(TimeSpan.FromMinutes(1))));

// Uploads are the only expensive endpoint (parse + persist, up to 5 MB), so they
// get their own fixed-window limiter instead of throttling the whole API.
builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("uploads", limiter =>
    {
        limiter.PermitLimit = 30;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
    });
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

// The React dev server (Vite) runs on 5173 and proxies /api here,
// but CORS is declared anyway so the API can be consumed directly.
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
    .AllowAnyHeader()
    .AllowAnyMethod()));

var app = builder.Build();

app.UseResponseCompression();
app.UseCors();
app.UseRateLimiter();
app.UseOutputCache();
app.UseStaticFiles(); // Vendored swagger-ui assets under wwwroot/swagger.

app.MapLogEndpoints();

app.MapOpenApi();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    // Keep the original JSON shape (status + utc) the web front end expects,
    // plus the per-check breakdown for anyone debugging storage.
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new
        {
            status = report.Status == HealthStatus.Healthy ? "ok" : "error",
            utc = DateTime.UtcNow,
            checks = report.Entries.ToDictionary(e => e.Key, e => e.Value.Status.ToString())
        });
    }
}).WithTags("Health");

// Open http://host:port/ and land directly in the API docs — the API serves
// nothing else at the root, and the UI is the best front page for it.
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

// Interactive UI. The swagger-ui-dist assets (v5.36.0) are vendored under
// wwwroot/swagger and served by the static-file middleware, so the docs work
// with no internet access and no CDN third-party dependency.
app.MapGet("/swagger", () => Results.Content(SwaggerUiHtml(), "text/html"))
   .ExcludeFromDescription();

static string SwaggerUiHtml() =>
    """
    <!DOCTYPE html>
    <html>
      <head>
        <title>OBDeleven Log Parser API</title>
        <meta charset="utf-8" />
        <link rel="stylesheet" href="/swagger/swagger-ui.css" />
      </head>
      <body>
        <div id="swagger-ui"></div>
        <script src="/swagger/swagger-ui-bundle.js"></script>
        <script src="/swagger/swagger-ui-standalone-preset.js"></script>
        <script>
          window.onload = () =>
            window.SwaggerUIBundle({ url: "/openapi/v1.json", dom_id: "#swagger-ui" });
        </script>
      </body>
    </html>
    """;

app.Run();

/// <summary>Exposed so the integration tests can host this app via WebApplicationFactory.</summary>
public partial class Program;
