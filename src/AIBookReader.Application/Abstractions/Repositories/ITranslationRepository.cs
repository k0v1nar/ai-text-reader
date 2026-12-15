using TranslationEntity = AIBookReader.Domain.Translation.Translation;

namespace AIBookReader.Application.Abstractions.Repositories;

public interface ITranslationRepository
{
    Task<TranslationEntity?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<TranslationEntity?> GetByChapterIdAsync(Guid chapterId, CancellationToken ct = default);
    Task<IReadOnlyList<TranslationEntity>> GetByChapterIdsAsync(IEnumerable<Guid> chapterIds, CancellationToken ct = default);
    Task AddAsync(TranslationEntity translation, CancellationToken ct = default);
    Task UpdateAsync(TranslationEntity translation, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    Task DeleteRangeAsync(IEnumerable<Guid> ids, CancellationToken ct = default);
}