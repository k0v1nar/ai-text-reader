using AIBookReader.Application.Abstractions.Repositories;
using Microsoft.EntityFrameworkCore;
using TranslationEntity = AIBookReader.Domain.Translation.Translation;

namespace AIBookReader.Infrastructure.Persistence.Repositories;

public sealed class TranslationRepository : ITranslationRepository
{
    private readonly AppDbContext _db;

    public TranslationRepository(AppDbContext db) => _db = db;

    public async Task<TranslationEntity?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await _db.Translations.FirstOrDefaultAsync(t => t.Id == id, ct);

    public async Task<TranslationEntity?> GetByChapterIdAsync(Guid chapterId, CancellationToken ct = default) =>
        await _db.Translations.FirstOrDefaultAsync(t => t.ChapterId == chapterId, ct);

    public async Task<IReadOnlyList<TranslationEntity>> GetByChapterIdsAsync(
        IEnumerable<Guid> chapterIds, CancellationToken ct = default)
    {
        var list = chapterIds.ToList();
        if (list.Count == 0) return Array.Empty<TranslationEntity>();
        return await _db.Translations.Where(t => list.Contains(t.ChapterId)).ToListAsync(ct);
    }

    public async Task AddAsync(TranslationEntity translation, CancellationToken ct = default)
    {
        _db.Translations.Add(translation);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(TranslationEntity translation, CancellationToken ct = default)
    {
        _db.Translations.Update(translation);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var translation = await _db.Translations.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (translation is null) return false;

        var jobs = await _db.TranslationJobs
            .Where(j => j.TranslationId == id)
            .ToListAsync(ct);
        _db.TranslationJobs.RemoveRange(jobs);

        _db.Translations.Remove(translation);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task DeleteRangeAsync(IEnumerable<Guid> ids, CancellationToken ct = default)
    {
        var idList = ids.ToList();
        if (idList.Count == 0) return;

        var jobs = await _db.TranslationJobs
            .Where(j => idList.Contains(j.TranslationId))
            .ToListAsync(ct);
        _db.TranslationJobs.RemoveRange(jobs);

        var translations = await _db.Translations
            .Where(t => idList.Contains(t.Id))
            .ToListAsync(ct);
        _db.Translations.RemoveRange(translations);

        await _db.SaveChangesAsync(ct);
    }
}