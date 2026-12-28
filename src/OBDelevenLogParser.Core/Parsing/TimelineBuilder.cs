using OBDelevenLogParser.Core.Models;

namespace OBDelevenLogParser.Core.Parsing;

/// <summary>
/// Flattens every fault of every module into chronological <see cref="TimelineEvent"/>s.
/// Events without a snapshot date sort last so the UI can show them as "undated".
/// </summary>
public static class TimelineBuilder
{
    public static IReadOnlyList<TimelineEvent> Build(OBDLog log) =>
        log.Modules
            .SelectMany(module => module.Faults.Select(fault => ToEvent(module, fault)))
            .OrderBy(e => e.Date ?? DateTime.MaxValue)
            .ThenBy(e => e.ModuleId, StringComparer.Ordinal)
            .ThenBy(e => e.Code, StringComparer.Ordinal)
            .ToList();

    private static TimelineEvent ToEvent(EcuModule module, FaultEntry fault)
    {
        var s = fault.Snapshot;
        return new TimelineEvent(
            ModuleId: module.Id,
            Module: module.SystemDescription,
            Code: fault.Code,
            Description: fault.Description,
            Status: fault.Status,
            Date: s.Date,
            Priority: s.Priority,
            FrequencyCounter: s.FrequencyCounter,
            UnlearningCounter: s.UnlearningCounter,
            MileageKm: s.MileageKm,
            EngineRpm: s.EngineRpm,
            VehicleSpeedKmh: s.VehicleSpeedKmh,
            CoolantTempC: s.CoolantTempC,
            IntakeAirTempC: s.IntakeAirTempC,
            AmbientPressureMbar: s.AmbientPressureMbar,
            Voltage: s.Voltage
        );
    }
}
