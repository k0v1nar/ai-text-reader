using AIBookReader.Api.Hubs;
using AIBookReader.Application.Abstractions;
using AIBookReader.Contracts;
using AIBookReader.Domain;
using AIBookReader.Domain.Translation;
using MassTransit;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace AIBookReader.Api.Consumers;

public sealed class TranslationFailedConsumer : IConsumer<TranslationFailedMessage>
{
    private readonly IAppDbContext _db;
    private readonly ICacheService _cache;
    private readonly IHubContext<NotificationHub> _hub;
    private readonly ILogger<TranslationFailedConsumer> _log;

    public TranslationFailedConsumer(
        IAppDbContext db,
        ICacheService cache,
        IHubContext<NotificationHub> hub,
        ILogger<TranslationFailedConsumer> log)
    {
        _db = db;
        _cache = cache;
        _hub = hub;
        _log = log;
    }

    public async Task Consume(ConsumeContext<TranslationFailedMessage> context)
    {
        var msg = context.Message;

        var translation = await _db.Translations
            .FirstOrDefaultAsync(t => t.Id == msg.TranslationId, context.CancellationToken);

        if (translation is null)
        {
            _log.LogWarning("Translation {Id} not found, ignoring failure.", msg.TranslationId);
            return;
        }

        if (translation.Status == TranslationStatus.Failed)
        {
            _log.LogInformation("Translation {Id} already failed, ignoring duplicate.", msg.TranslationId);
            return;
        }

        translation.Fail(msg.Error);

        Guid? bookId = null;
        var chapter = await _db.Chapters
            .FirstOrDefaultAsync(c => c.Id == msg.ChapterId, context.CancellationToken);

        if (chapter is not null)
        {
            chapter.MarkFailed();
            bookId = chapter.BookId;

            var book = await _db.Books
                .FirstOrDefaultAsync(b => b.Id == chapter.BookId, context.CancellationToken);
            book?.RecalcStatus();
        }

        _db.AuditEvents.Add(Domain.Audit.AuditEvent.Log(
            null, "Translation", msg.TranslationId.ToString(), "translation.failed",
            System.Text.Json.JsonSerializer.Serialize(new { error = msg.Error, attempts = msg.AttemptCount })));

        await _db.SaveChangesAsync(context.CancellationToken);

        await _cache.RemoveAsync($"chapter:{msg.ChapterId}:translation", context.CancellationToken);

        await _hub.Clients.Group($"chapter:{msg.ChapterId}")
            .SendAsync("TranslationFailed", msg.ChapterId, msg.Error, msg.AttemptCount, context.CancellationToken);

        if (bookId.HasValue)
            await _hub.Clients.Group($"book:{bookId.Value}")
                .SendAsync("BookStatusChanged", bookId.Value, context.CancellationToken);

        await _hub.Clients.Group("admin:queue")
            .SendAsync("QueueChanged", context.CancellationToken);
    }
}