namespace OBDelevenLogParser.Core.Models;

/// <summary>
/// Freeze-frame sensor readings captured by the ECU at the moment a fault was recorded.
/// Fields missing from the export default to 0 / null.
/// </summary>
public record FaultSnapshot(
    int Priority,
    int FrequencyCounter,
    int UnlearningCounter,
    int MileageKm,
    double EngineRpm,
    double VehicleSpeedKmh,
    double CoolantTempC,
    double IntakeAirTempC,
    double AmbientPressureMbar,
    double Voltage,
    string DynamicData,
    DateTime? Date);
