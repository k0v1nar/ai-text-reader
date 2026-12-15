using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Domain.Audit;

namespace AIBookReader.Infrastructure.Audit;

public sealed class AuditLogger : IAuditLogger
{
    private readonly Persistence.AppDbContext _db;
    private readonly ICurrentUser _user;

    public AuditLogger(Persistence.AppDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task LogAsync(string entityType, string entityId, string action,
        string? payloadJson = null, CancellationToken ct = default)
    {
        _db.AuditEvents.Add(AuditEvent.Log(_user.UserId, entityType, entityId, action, payloadJson));
        await _db.SaveChangesAsync(ct);
    }
}