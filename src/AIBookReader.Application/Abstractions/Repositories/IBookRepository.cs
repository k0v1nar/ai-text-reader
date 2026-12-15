using AIBookReader.Domain.Catalog;

namespace AIBookReader.Application.Abstractions.Repositories;

public interface IBookRepository
{
    Task<IReadOnlyList<Book>> GetAllAsync(CancellationToken ct = default);

    Task<(IReadOnlyList<Book> Items, int Total)> GetPagedAsync(
        string? search,
        string? status,
        string sortBy,
        bool sortDesc,
        int page,
        int pageSize,
        CancellationToken ct = default);

    Task<Book?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Book?> GetByIdWithChaptersAsync(Guid id, CancellationToken ct = default);

    Task AddAsync(Book book, CancellationToken ct = default);
    Task UpdateAsync(Book book, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
}