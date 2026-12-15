using AIBookReader.Domain.Catalog;

namespace AIBookReader.Application.Abstractions.Repositories;

public interface IImportJobRepository
{
    Task AddAsync(ImportJob job, CancellationToken ct = default);
    Task UpdateAsync(ImportJob job, CancellationToken ct = default);
}