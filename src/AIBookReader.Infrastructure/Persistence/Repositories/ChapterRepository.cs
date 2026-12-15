using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Domain;
using AIBookReader.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace AIBookReader.Infrastructure.Persistence.Repositories;

public sealed class ChapterRepository : IChapterRepository
{
    private readonly AppDbContext _db;

    public ChapterRepository(AppDbContext db) => _db = db;

    public async Task<(IReadOnlyList<Chapter> Items, int Total)> GetPagedByBookAsync(
    Guid bookId,
    string? search,
    string? status,
    int page,
    int pageSize,
    CancellationToken ct = default)
    {
        var query = _db.Chapters.AsNoTracking().Where(c => c.BookId == bookId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(c => c.Title != null && EF.Functions.ILike(c.Title, pattern));
        }

        if (!string.IsNullOrWhiteSpace(status)
            && Enum.TryParse<ChapterStatus>(status, ignoreCase: true, out var st))
        {
            query = query.Where(c => c.Status == st);
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(c => c.Number)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<(IReadOnlyList<Chapter> Items, int Total)> GetPagedAsync(
        string? status,
        Guid? bookId,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = _db.Chapters.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(status)
            && Enum.TryParse<ChapterStatus>(status, ignoreCase: true, out var st))
        {
            query = query.Where(c => c.Status == st);
        }

        if (bookId is not null)
            query = query.Where(c => c.BookId == bookId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(c => c.Title != null && EF.Functions.ILike(c.Title, pattern));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(c => c.UpdatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<Chapter?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await _db.Chapters.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<IReadOnlyList<Chapter>> GetByBookIdAsync(Guid bookId, CancellationToken ct = default) =>
        await _db.Chapters
            .Where(c => c.BookId == bookId)
            .OrderBy(c => c.Number)
            .ToListAsync(ct);

    public async Task UpdateAsync(Chapter chapter, CancellationToken ct = default)
    {
        _db.Chapters.Update(chapter);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var chapter = await _db.Chapters.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (chapter is null) return false;

        var translationIds = await _db.Translations
            .Where(t => t.ChapterId == id)
            .Select(t => t.Id)
            .ToListAsync(ct);

        if (translationIds.Count > 0)
        {
            var jobs = await _db.TranslationJobs
                .Where(j => translationIds.Contains(j.TranslationId))
                .ToListAsync(ct);
            _db.TranslationJobs.RemoveRange(jobs);

            var translations = await _db.Translations
                .Where(t => translationIds.Contains(t.Id))
                .ToListAsync(ct);
            _db.Translations.RemoveRange(translations);
        }

        _db.Chapters.Remove(chapter);
        await _db.SaveChangesAsync(ct);
        return true;
    }
}