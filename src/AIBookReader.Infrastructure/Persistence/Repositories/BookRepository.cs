using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace AIBookReader.Infrastructure.Persistence.Repositories;

public sealed class BookRepository : IBookRepository
{
    private readonly AppDbContext _db;

    public BookRepository(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<Book>> GetAllAsync(CancellationToken ct = default) =>
        await _db.Books.OrderByDescending(b => b.CreatedAt).ToListAsync(ct);

    public async Task<(IReadOnlyList<Book> Items, int Total)> GetPagedAsync(
    string? search,
    string? status,
    string sortBy,
    bool sortDesc,
    int page,
    int pageSize,
    CancellationToken ct = default)
    {
        var query = _db.Books.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(b =>
                EF.Functions.ILike(b.Title, pattern) ||
                (b.Author != null && EF.Functions.ILike(b.Author, pattern)));
        }

        if (!string.IsNullOrWhiteSpace(status)
            && Enum.TryParse<Domain.BookStatus>(status, ignoreCase: true, out var st))
        {
            query = query.Where(b => b.Status == st);
        }

        var total = await query.CountAsync(ct);

        query = sortBy.ToLowerInvariant() switch
        {
            "title" => sortDesc ? query.OrderByDescending(b => b.Title) : query.OrderBy(b => b.Title),
            "author" => sortDesc ? query.OrderByDescending(b => b.Author) : query.OrderBy(b => b.Author),
            "status" => sortDesc ? query.OrderByDescending(b => b.Status) : query.OrderBy(b => b.Status),
            _ => sortDesc ? query.OrderByDescending(b => b.CreatedAt) : query.OrderBy(b => b.CreatedAt),
        };

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<Book?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await _db.Books.FirstOrDefaultAsync(b => b.Id == id, ct);

    public async Task<Book?> GetByIdWithChaptersAsync(Guid id, CancellationToken ct = default) =>
        await _db.Books.Include(b => b.Chapters).FirstOrDefaultAsync(b => b.Id == id, ct);

    public async Task AddAsync(Book book, CancellationToken ct = default)
    {
        _db.Books.Add(book);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Book book, CancellationToken ct = default)
    {
        _db.Books.Update(book);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == id, ct);
        if (book is null) return false;

        _db.Books.Remove(book);
        await _db.SaveChangesAsync(ct);
        return true;
    }
}