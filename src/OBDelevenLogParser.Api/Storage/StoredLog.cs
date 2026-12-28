using OBDelevenLogParser.Core.Models;

namespace OBDelevenLogParser.Api.Storage;

public record StoredLog(
    string Id,
    string FileName,
    DateTime UploadedUtc,
    OBDLog Log);
