namespace OBDelevenLogParser.Core.Models;

/// <summary>Root of a parsed OBDeleven vehicle history log export.</summary>
public record OBDLog(
    DateTime LogDate,
    VehicleInfo Vehicle,
    List<EcuModule> Modules);
