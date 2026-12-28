using System.Globalization;
using OBDelevenLogParser.Core.Models;

namespace OBDelevenLogParser.Core.Parsing;

/// <summary>
/// Maps the raw "Key - Value" fields collected from a fault block onto a typed
/// <see cref="FaultSnapshot"/>. Values carry units ("436.00 1/min"), so the
/// numeric part is split off before parsing. Missing keys fall back to defaults.
/// </summary>
public static class SnapshotMapping
{
    public static FaultSnapshot ToSnapshot(this IReadOnlyDictionary<string, string> fields) => new(
        Priority:            fields.Int("Priority"),
        FrequencyCounter:    fields.Int("Malfunction frequency counter"),
        UnlearningCounter:   fields.Int("Unlearning counter"),
        MileageKm:           fields.Int("km-Mileage"),
        EngineRpm:           fields.Double("Engine speed"),
        VehicleSpeedKmh:     fields.Double("Vehicle speed"),
        CoolantTempC:        fields.Double("Coolant temperature"),
        IntakeAirTempC:      fields.Double("Intake air temperature"),
        AmbientPressureMbar: fields.Double("Ambient air pressure"),
        Voltage:             fields.Double("Voltage terminal 30"),
        DynamicData:         fields.String("Dynamic environmental data"),
        Date:                fields.TryGetValue("date", out var d) && DateTime.TryParse(d, out var dt) ? dt : null
    );

    private static double Double(this IReadOnlyDictionary<string, string> f, string key) =>
        f.TryGetValue(key, out var v)
        && double.TryParse(v.Split(' ')[0], CultureInfo.InvariantCulture, out var n) ? n : 0;

    private static int Int(this IReadOnlyDictionary<string, string> f, string key) =>
        f.TryGetValue(key, out var v)
        && int.TryParse(v.Split(' ')[0], CultureInfo.InvariantCulture, out var n) ? n : 0;

    private static string String(this IReadOnlyDictionary<string, string> f, string key) =>
        f.GetValueOrDefault(key, "");
}
