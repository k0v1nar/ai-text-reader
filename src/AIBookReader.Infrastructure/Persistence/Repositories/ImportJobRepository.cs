using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Domain.Catalog;

namespace AIBookReader.Infrastructure.Persistence.Repositories;

public sealed class ImportJobRepository : IImportJobRepository
{
    private readonly AppDbContext _db;

    public ImportJobRepository(AppDbContext db) => _db = db;

    public async Task AddAsync(ImportJob job, CancellationToken ct = default)
    {
        _db.ImportJobs.Add(job);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(ImportJob job, CancellationToken ct = default)
    {
        _db.ImportJobs.Update(job);
        await _db.SaveChangesAsync(ct);
    }
}