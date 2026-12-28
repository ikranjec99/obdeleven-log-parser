using OBDelevenLogParser.Core.Parsing;

namespace OBDelevenLogParser.Tests;

public class TimelineTests
{
    private static Core.Models.OBDLog TimelineLog() =>
        OBDParser.Parse(TestLogs.TimelineLog());

    [Fact]
    public void Build_FlattensFaultsAcrossAllModules()
    {
        var events = TimelineBuilder.Build(TimelineLog());

        Assert.Equal(4, events.Count); // 2 in module 01, 2 in module 19
        Assert.Contains(events, e => e.ModuleId == "01 Engine" && e.Code == "P008700");
        Assert.Contains(events, e => e.ModuleId == "01 Engine" && e.Code == "P008A00");
        Assert.Contains(events, e => e.ModuleId == "19 CAN Gateway" && e.Code == "U010000");
        Assert.Contains(events, e => e.ModuleId == "19 CAN Gateway" && e.Code == "P008700");
    }

    [Fact]
    public void Build_SortsChronologically()
    {
        var dated = TimelineBuilder.Build(TimelineLog())
            .Where(e => e.Date is not null)
            .Select(e => e.Date!.Value)
            .ToList();

        Assert.Equal(dated.OrderBy(d => d), dated);
        Assert.Equal(new DateTime(2026, 1, 14, 9, 32, 10), dated.First());
        Assert.Equal(new DateTime(2026, 3, 23, 14, 2, 52), dated.Last());
    }

    [Fact]
    public void Build_UndatedEvents_SortLast()
    {
        var events = TimelineBuilder.Build(TimelineLog());

        Assert.Null(events[^1].Date);
        Assert.All(events.Take(events.Count - 1), e => Assert.NotNull(e.Date));
    }

    [Fact]
    public void Build_MapsSnapshotFieldsOntoEvent()
    {
        var ev = TimelineBuilder.Build(TimelineLog())
            .Single(e => e.Code == "P008700" && e.ModuleId == "01 Engine");

        Assert.Equal("R4 2.0l TDI", ev.Module);
        Assert.Equal("Fuel Rail/System Pressure - Too Low", ev.Description);
        Assert.Equal("Intermittent", ev.Status);
        Assert.Equal(128040, ev.MileageKm);
        Assert.Equal(436.0, ev.EngineRpm);
    }
}
