using AIBookReader.Contracts;

namespace AIBookReader.Application.Abstractions;

public interface ITranslationQueue
{
    Task PublishAsync(TranslateChapterMessage message, CancellationToken ct = default);
}