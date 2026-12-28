using OBDelevenLogParser.Core.Models;

namespace OBDelevenLogParser.Api.Contracts;

public record TimelineResponse(
    DateTime? From,
    DateTime? To,
    int Count,
    IReadOnlyList<TimelineEvent> Events);
