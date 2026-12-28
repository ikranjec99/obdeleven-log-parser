namespace OBDelevenLogParser.Core.Models;

/// <summary>
/// A fault flattened across all modules into a single chronological event.
/// This is the projection the timeline table and sensor charts are rendered from.
/// </summary>
public record TimelineEvent(
    string ModuleId,
    string Module,
    string Code,
    string Description,
    string Status,
    DateTime? Date,
    int Priority,
    int FrequencyCounter,
    int UnlearningCounter,
    int MileageKm,
    double EngineRpm,
    double VehicleSpeedKmh,
    double CoolantTempC,
    double IntakeAirTempC,
    double AmbientPressureMbar,
    double Voltage);
