namespace OBDelevenLogParser.Tests;

/// <summary>
/// Shared log fixtures. Each fixture mirrors the real export format:
/// tab-indented header block, two-digit module headers, DTC lines and
/// "Key - Value" snapshot fields.
/// </summary>
internal static class TestLogs
{
    public static string[] Minimal() =>
    [
        "OBDeleven vehicle history log",
        "Date: 2026-04-18 14:17:58",
        "",
        "\tVIN: WVWWF7AU9JW062918",
        "\tCar: Volkswagen Golf 7R",
        "\tYear: 2018",
        "\tBody type: UNKNOWN",
        "\tEngine: DJHA 228 kW (310 hp) 2L",
        "\tMileage: 131921 km",
        "",
        "---------------------------------------------------------------",
        "01 Engine",
        "\t\tSystem description: R4 2.0l TDI",
        "\t\tSoftware number: 05L906022JN",
        "\t\tSoftware version: 1985",
        "",
        "\t\tFaults:",
        "\t\t\t\tP008700 - Fuel Rail/System Pressure - Too Low",
        "\t\t\t\tIntermittent",
        "\t\t\t\t\tPriority - 2",
        "\t\t\t\tMalfunction frequency counter - 1",
        "\t\t\t\tUnlearning counter - 30",
        "\t\t\t\tkm-Mileage - 131206 km",
        "\t\t\t\tEngine speed - 436.00 1/min",
        "\t\t\t\tVehicle speed - 0 km/h",
        "\t\t\t\tCoolant temperature - 20 °C",
        "\t\t\t\tIntake air temperature - 21 °C",
        "\t\t\t\tAmbient air pressure - 990 mbar",
        "\t\t\t\tVoltage terminal 30 - 11.680 V",
        "\t\t\t\tDynamic environmental data - 20961E44D20BAA20",
        "\t\t\t\tdate - 2026-03-23 14:02:52",
    ];

    public static string[] NoFaults() =>
    [
        "OBDeleven vehicle history log",
        "Date: 2026-04-18 14:17:58",
        "",
        "\tVIN: WVWWF7AU9JW062918",
        "\tCar: Volkswagen Golf 7R",
        "\tYear: 2018",
        "\tEngine: DJHA 228 kW (310 hp) 2L",
        "\tMileage: 131921 km",
        "",
        "---------------------------------------------------------------",
        "01 Engine",
        "\t\tSystem description: R4 2.0l TDI",
        "\t\tSoftware number: 05L906022JN",
        "\t\tFaults:",
        "\t\t\t\tP008700 - Fuel Rail/System Pressure - Too Low",
        "\t\t\t\tIntermittent",
    ];

    /// <summary>Two modules; three dated faults plus one fault without a date line.</summary>
    public static string[] TimelineLog() =>
    [
        "OBDeleven vehicle history log",
        "Date: 2026-04-18 14:17:58",
        "",
        "\tVIN: WVWWF7AU9JW062918",
        "\tCar: Volkswagen Golf 7R",
        "\tYear: 2018",
        "\tEngine: DJHA 228 kW (310 hp) 2L",
        "\tMileage: 131921 km",
        "",
        "01 Engine",
        "\t\tSystem description: R4 2.0l TDI",
        "\t\tFaults:",
        "\t\t\t\tP008700 - Fuel Rail/System Pressure - Too Low",
        "\t\t\t\tIntermittent",
        "\t\t\t\tEngine speed - 436.00 1/min",
        "\t\t\t\tkm-Mileage - 128040 km",
        "\t\t\t\tdate - 2026-01-14 09:32:10",
        "\t\t\t\tP008A00 - Low Pressure Fuel System Pressure - Too Low",
        "\t\t\t\tIntermittent",
        "\t\t\t\tEngine speed - 641.00 1/min",
        "\t\t\t\tkm-Mileage - 131206 km",
        "\t\t\t\tdate - 2026-03-23 14:02:52",
        "19 CAN Gateway",
        "\t\tSystem description: CAN Gateway",
        "\t\tFaults:",
        "\t\t\t\tU010000 - Lost Communication with Engine Control Module",
        "\t\t\t\tStatic",
        "\t\t\t\tEngine speed - 0.00 1/min",
        "\t\t\t\tdate - 2026-02-02 18:45:33",
        "\t\t\t\tP008700 - Fuel Rail/System Pressure - Too Low",
        "\t\t\t\tIntermittent",
    ];
}
