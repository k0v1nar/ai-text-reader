using AIBookReader.Domain.Common;

namespace AIBookReader.Domain.Audit;

public class AuditEvent : Entity<Guid>
{
    public Guid? UserId { get; private set; }
    public string EntityType { get; private set; } = default!;
    public string EntityId { get; private set; } = default!;
    public string Action { get; private set; } = default!;
    public string? PayloadJson { get; private set; }

    private AuditEvent() { }

    public static AuditEvent Log(Guid? userId, string entityType, string entityId, string action, string? payloadJson = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            EntityType = entityType,
            EntityId = entityId,
            Action = action,
            PayloadJson = payloadJson
        };
}