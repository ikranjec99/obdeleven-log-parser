using OBDelevenLogParser.Core.Parsing;

namespace OBDelevenLogParser.Tests;

public class ParserTests
{
    private static Core.Models.OBDLog ParseMinimal() =>
        OBDParser.Parse(TestLogs.Minimal());

    [Fact]
    public void Parse_VehicleInfo()
    {
        var log = ParseMinimal();

        Assert.Equal("WVWWF7AU9JW062918", log.Vehicle.Vin);
        Assert.Equal("Volkswagen Golf 7R", log.Vehicle.Car);
        Assert.Equal(2018, log.Vehicle.Year);
        Assert.Equal("DJHA 228 kW (310 hp) 2L", log.Vehicle.Engine);
        Assert.Equal(131921, log.Vehicle.Mileage);
    }

    [Fact]
    public void Parse_LogDate()
    {
        var log = ParseMinimal();

        Assert.Equal(new DateTime(2026, 4, 18, 14, 17, 58), log.LogDate);
    }

    [Fact]
    public void Parse_Module()
    {
        var log = ParseMinimal();
        var module = Assert.Single(log.Modules);

        Assert.Equal("01 Engine", module.Id);
        Assert.Equal("R4 2.0l TDI", module.SystemDescription);
        Assert.Equal("05L906022JN", module.SoftwareNumber);
    }

    [Fact]
    public void Parse_Fault()
    {
        var fault = Assert.Single(ParseMinimal().Modules).Faults.Single();

        Assert.Equal("P008700", fault.Code);
        Assert.Equal("Fuel Rail/System Pressure - Too Low", fault.Description);
        Assert.Equal("Intermittent", fault.Status);
    }

    [Fact]
    public void Parse_Snapshot()
    {
        var s = ParseMinimal().Modules.Single().Faults.Single().Snapshot;

        Assert.Equal(2, s.Priority);
        Assert.Equal(1, s.FrequencyCounter);
        Assert.Equal(30, s.UnlearningCounter);
        Assert.Equal(131206, s.MileageKm);
        Assert.Equal(436.0, s.EngineRpm);
        Assert.Equal(0.0, s.VehicleSpeedKmh);
        Assert.Equal(20.0, s.CoolantTempC);
        Assert.Equal(21.0, s.IntakeAirTempC);
        Assert.Equal(990.0, s.AmbientPressureMbar);
        Assert.Equal(11.68, s.Voltage);
        Assert.Equal("20961E44D20BAA20", s.DynamicData);
        Assert.Equal(new DateTime(2026, 3, 23, 14, 2, 52), s.Date);
    }

    [Fact]
    public void Parse_MissingSnapshotFields_FallBackToDefaults()
    {
        var s = OBDParser.Parse(TestLogs.NoFaults()).Modules.Single().Faults.Single().Snapshot;

        Assert.Equal(0, s.Priority);
        Assert.Equal(0, s.EngineRpm);
        Assert.Equal(0.0, s.Voltage);
        Assert.Equal("", s.DynamicData);
        Assert.Null(s.Date);
    }

    [Fact]
    public void Parse_MultipleModules()
    {
        var log = OBDParser.Parse(TestLogs.TimelineLog());

        Assert.Equal(2, log.Modules.Count);
        Assert.Equal("01 Engine", log.Modules[0].Id);
        Assert.Equal("19 CAN Gateway", log.Modules[1].Id);
    }
}
