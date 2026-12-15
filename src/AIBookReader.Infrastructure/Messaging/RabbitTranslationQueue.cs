using AIBookReader.Application.Abstractions;
using AIBookReader.Contracts;
using MassTransit;

namespace AIBookReader.Infrastructure.Messaging;

public sealed class RabbitTranslationQueue : ITranslationQueue
{
    private readonly IPublishEndpoint _publish;

    public RabbitTranslationQueue(IPublishEndpoint publish) => _publish = publish;

    public Task PublishAsync(TranslateChapterMessage message, CancellationToken ct = default) =>
        _publish.Publish(message, ct);
}