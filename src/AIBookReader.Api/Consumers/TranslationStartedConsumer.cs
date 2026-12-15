using AIBookReader.Api.Hubs;
using AIBookReader.Application.Abstractions;
using AIBookReader.Contracts;
using AIBookReader.Domain;
using AIBookReader.Domain.Translation;
using MassTransit;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Transactions;

namespace AIBookReader.Api.Consumers;

public sealed class TranslationStartedConsumer : IConsumer<TranslationStartedMessage>
{
    private readonly IAppDbContext _db;
    private readonly IHubContext<NotificationHub> _hub;
    private readonly ILogger<TranslationStartedConsumer> _log;

    public TranslationStartedConsumer(
        IAppDbContext db,
        IHubContext<NotificationHub> hub,
        ILogger<TranslationStartedConsumer> log)
    {
        _db = db;
        _hub = hub;
        _log = log;
    }

    public async Task Consume(ConsumeContext<TranslationStartedMessage> context)
    {
        var msg = context.Message;

        var translation = await _db.Translations
            .FirstOrDefaultAsync(t => t.Id == msg.TranslationId, context.CancellationToken);

        if (translation is null)
        {
            _log.LogWarning("Translation {Id} not found, ignoring started event.", msg.TranslationId);
            return;
        }

        if (translation.Status == TranslationStatus.Processing
            || translation.Status == TranslationStatus.Completed)
        {
            _log.LogInformation("Translation {Id} already {Status}, ignoring started event.",
                msg.TranslationId, translation.Status);
            return;
        }

        translation.MarkProcessing(msg.WorkerId);

        var chapter = await _db.Chapters
            .FirstOrDefaultAsync(c => c.Id == msg.ChapterId, context.CancellationToken);
        chapter?.MarkProcessing();

        _db.AuditEvents.Add(Domain.Audit.AuditEvent.Log(null, "Translation", msg.TranslationId.ToString(), "translation.processing"));

        await _db.SaveChangesAsync(context.CancellationToken);

        await _hub.Clients.Group("admin:queue")
            .SendAsync("QueueChanged", context.CancellationToken);
    }
}