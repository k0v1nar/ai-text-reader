using AIBookReader.Domain.Catalog;

namespace AIBookReader.Application.Abstractions.Repositories;

public interface IChapterRepository
{
    Task<Chapter?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Chapter>> GetByBookIdAsync(Guid bookId, CancellationToken ct = default);

    Task<(IReadOnlyList<Chapter> Items, int Total)> GetPagedByBookAsync(
        Guid bookId,
        string? search,
        string? status,
        int page,
        int pageSize,
        CancellationToken ct = default);

    Task<(IReadOnlyList<Chapter> Items, int Total)> GetPagedAsync(
        string? status,
        Guid? bookId,
        string? search,
        int page,
        int pageSize,
        CancellationToken ct = default);

    Task UpdateAsync(Chapter chapter, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
}