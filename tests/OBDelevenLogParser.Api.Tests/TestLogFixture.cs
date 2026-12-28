namespace OBDelevenLogParser.Api.Tests;

/// <summary>Same shape as the CLI test fixtures, kept inline so the API tests stay self-contained.</summary>
internal static class TestLogFixture
{
    public const string ValidLog = "" +
        "OBDeleven vehicle history log\n" +
        "Date: 2026-04-18 14:17:58\n" +
        "\n" +
        "\tVIN: WVWWF7AU9JW062918\n" +
        "\tCar: Volkswagen Golf 7R\n" +
        "\tYear: 2018\n" +
        "\tEngine: DJHA 228 kW (310 hp) 2L\n" +
        "\tMileage: 131921 km\n" +
        "\n" +
        "01 Engine\n" +
        "\t\tSystem description: R4 2.0l TDI\n" +
        "\t\tSoftware number: 05L906022JN\n" +
        "\t\tFaults:\n" +
        "\t\t\t\tP008700 - Fuel Rail/System Pressure - Too Low\n" +
        "\t\t\t\tIntermittent\n" +
        "\t\t\t\tPriority - 2\n" +
        "\t\t\t\tEngine speed - 436.00 1/min\n" +
        "\t\t\t\tkm-Mileage - 131206 km\n" +
        "\t\t\t\tVoltage terminal 30 - 11.680 V\n" +
        "\t\t\t\tdate - 2026-03-23 14:02:52\n";
}
