namespace AIBookReader.Application.Common.Abstractions;

public interface IAuditLogger
{
    Task LogAsync(string entityType, string entityId, string action,
        string? payloadJson = null, CancellationToken ct = default);
}