using AIBookReader.Domain.Audit;

namespace AIBookReader.Application.Abstractions.Repositories;

public interface IAuditEventRepository
{
    Task<(IReadOnlyList<AuditEvent> Items, int Total)> GetPagedAsync(
        Guid? userId,
        string? entityType,
        Guid? entityId,
        string? action,
        int page,
        int pageSize,
        CancellationToken ct = default);

    Task AddAsync(AuditEvent evt, CancellationToken ct = default);
}