using System.Text;
using OBDelevenLogParser.Api.Contracts;
using OBDelevenLogParser.Api.Storage;
using OBDelevenLogParser.Core.Models;
using OBDelevenLogParser.Core.Parsing;

namespace OBDelevenLogParser.Api.Endpoints;

public static class LogEndpoints
{
    public const long MaxUploadBytes = 5 * 1024 * 1024;

    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".txt", ".log" };

    public static IEndpointRouteBuilder MapLogEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/logs").WithTags("Logs");

        // Uploads are the only expensive endpoint, so they carry the "uploads"
        // rate-limiting policy configured in Program.cs (429 when exceeded).
        group.MapPost("/", UploadAsync).DisableAntiforgery().RequireRateLimiting("uploads");
        group.MapGet("/", ListAll);
        // Stored logs never change, so the two read-by-id endpoints are safe to
        // cache briefly (policy configured in Program.cs).
        group.MapGet("/{id}", GetById).CacheOutput("short");
        group.MapGet("/{id}/timeline", GetTimeline).CacheOutput("short");
        group.MapDelete("/{id}", Delete);

        return app;
    }

    /// <summary>Accepts a multipart OBDeleven export, parses it and stores the typed result.</summary>
    static async Task<IResult> UploadAsync(
        IFormFile? file,
        ILogRepository repository,
        CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return Results.BadRequest(new ErrorResponse("Upload a non-empty file in the 'file' form field."));

        var extension = Path.GetExtension(file.FileName);
        if (!AllowedExtensions.Contains(extension))
            return Results.BadRequest(new ErrorResponse(
                $"Unsupported file type '{extension}'. Expected an OBDeleven export (.txt or .log)."));

        if (file.Length > MaxUploadBytes)
            return Results.Json(
                new ErrorResponse($"File is too large ({file.Length:N0} bytes). Maximum upload size is {MaxUploadBytes:N0} bytes."),
                statusCode: StatusCodes.Status413PayloadTooLarge);

        OBDLog log;
        try
        {
            using var reader = new StreamReader(file.OpenReadStream(), Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            var text = await reader.ReadToEndAsync(ct);
            var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            log = OBDParser.Parse(lines);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Results.Json(
                new ErrorResponse("Could not parse the file as an OBDeleven log export."),
                statusCode: StatusCodes.Status422UnprocessableEntity);
        }

        // A file that yields neither modules nor a VIN is not an OBDeleven export.
        if (log.Modules.Count == 0 && string.IsNullOrWhiteSpace(log.Vehicle.Vin))
            return Results.Json(
                new ErrorResponse("The file does not look like an OBDeleven log export."),
                statusCode: StatusCodes.Status422UnprocessableEntity);

        var stored = await repository.AddAsync(file.FileName, log);
        return Results.Created($"/api/logs/{stored.Id}", ToSummary(stored));
    }

    static async Task<IResult> ListAll(ILogRepository repository)
    {
        var logs = await repository.GetAllAsync();
        return Results.Ok(logs.Select(ToSummary));
    }

    static async Task<IResult> GetById(string id, ILogRepository repository)
    {
        var stored = await repository.GetAsync(id);
        return stored is null
            ? Results.NotFound(new ErrorResponse($"Log '{id}' was not found."))
            : Results.Ok(stored.Log);
    }

    /// <summary>Flattened, chronological fault events for the timeline table and sensor charts.</summary>
    static async Task<IResult> GetTimeline(string id, ILogRepository repository)
    {
        var stored = await repository.GetAsync(id);
        if (stored is null)
            return Results.NotFound(new ErrorResponse($"Log '{id}' was not found."));

        var events = TimelineBuilder.Build(stored.Log);
        var dated = events.Where(e => e.Date is not null).Select(e => e.Date!.Value).ToList();

        return Results.Ok(new TimelineResponse(
            From: dated.Count > 0 ? dated.Min() : (DateTime?)null,
            To: dated.Count > 0 ? dated.Max() : (DateTime?)null,
            Count: events.Count,
            Events: events));
    }

    static async Task<IResult> Delete(string id, ILogRepository repository) =>
        await repository.RemoveAsync(id)
            ? Results.NoContent()
            : Results.NotFound(new ErrorResponse($"Log '{id}' was not found."));

    static LogSummary ToSummary(StoredLog stored) => new(
        Id: stored.Id,
        FileName: stored.FileName,
        UploadedUtc: stored.UploadedUtc,
        LogDate: stored.Log.LogDate,
        Car: stored.Log.Vehicle.Car,
        Year: stored.Log.Vehicle.Year,
        Vin: stored.Log.Vehicle.Vin,
        Engine: stored.Log.Vehicle.Engine,
        MileageKm: stored.Log.Vehicle.Mileage,
        ModuleCount: stored.Log.Modules.Count,
        FaultCount: stored.Log.Modules.Sum(m => m.Faults.Count));
}
