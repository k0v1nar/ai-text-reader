using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Domain.Audit;
using Microsoft.EntityFrameworkCore;

namespace AIBookReader.Infrastructure.Persistence.Repositories;

public sealed class AuditEventRepository : IAuditEventRepository
{
    private readonly AppDbContext _db;

    public AuditEventRepository(AppDbContext db) => _db = db;

    public async Task<(IReadOnlyList<AuditEvent> Items, int Total)> GetPagedAsync(
        Guid? userId,
        string? entityType,
        Guid? entityId,
        string? action,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = _db.AuditEvents.AsNoTracking().AsQueryable();

        if (userId is not null)
            query = query.Where(e => e.UserId == userId.Value);

        if (!string.IsNullOrWhiteSpace(entityType))
            query = query.Where(e => e.EntityType == entityType);

        if (entityId is not null)
        {
            var entityIdStr = entityId.Value.ToString();
            query = query.Where(e => e.EntityId == entityIdStr);
        }

        if (!string.IsNullOrWhiteSpace(action))
            query = query.Where(e => e.Action == action);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(e => e.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task AddAsync(AuditEvent evt, CancellationToken ct = default)
    {
        _db.AuditEvents.Add(evt);
        await _db.SaveChangesAsync(ct);
    }
}