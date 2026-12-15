using AIBookReader.Domain.Translation;

namespace AIBookReader.Application.Abstractions.Repositories;

public interface ITranslationJobRepository
{
    Task AddAsync(TranslationJob job, CancellationToken ct = default);
}