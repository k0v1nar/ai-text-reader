namespace AIBookReader.Contracts.Http.Audit;

public sealed record AuditEventDto(
    Guid Id,
    Guid? UserId,
    string EntityType,
    string EntityId,
    string Action,
    string? PayloadJson,
    DateTime CreatedAt);