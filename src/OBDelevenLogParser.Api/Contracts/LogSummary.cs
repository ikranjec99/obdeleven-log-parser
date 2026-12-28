namespace OBDelevenLogParser.Api.Contracts;

/// <summary>Lightweight projection returned by the list and upload endpoints.</summary>
public record LogSummary(
    string Id,
    string FileName,
    DateTime UploadedUtc,
    DateTime LogDate,
    string Car,
    int Year,
    string Vin,
    string Engine,
    int MileageKm,
    int ModuleCount,
    int FaultCount);
