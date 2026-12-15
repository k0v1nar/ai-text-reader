using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Domain.Translation;

namespace AIBookReader.Infrastructure.Persistence.Repositories;

public sealed class TranslationJobRepository : ITranslationJobRepository
{
    private readonly AppDbContext _db;

    public TranslationJobRepository(AppDbContext db) => _db = db;

    public async Task AddAsync(TranslationJob job, CancellationToken ct = default)
    {
        _db.TranslationJobs.Add(job);
        await _db.SaveChangesAsync(ct);
    }
}