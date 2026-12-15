using AIBookReader.Api.Hubs;
using AIBookReader.Application.Abstractions;
using AIBookReader.Contracts;
using AIBookReader.Domain;
using AIBookReader.Domain.Translation;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace AIBookReader.Api.Workers;

public sealed class StuckJobWatchdog : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHubContext<NotificationHub> _hub;
    private readonly ILogger<StuckJobWatchdog> _log;

    private static readonly TimeSpan ProcessingTimeout = TimeSpan.FromMinutes(60);
    private static readonly TimeSpan QueuedTimeout = TimeSpan.FromMinutes(30);

    public StuckJobWatchdog(
        IServiceScopeFactory scopeFactory,
        IHubContext<NotificationHub> hub,
        ILogger<StuckJobWatchdog> log)
    {
        _scopeFactory = scopeFactory;
        _hub = hub;
        _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await SweepAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _log.LogError(ex, "Watchdog tick failed.");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // graceful shutdown
        }
    }

    private async Task SweepAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
        var queue = scope.ServiceProvider.GetRequiredService<ITranslationQueue>();
        var cache = scope.ServiceProvider.GetRequiredService<ICacheService>();

        var now = DateTime.UtcNow;
        var processingThreshold = now - ProcessingTimeout;
        var queuedThreshold = now - QueuedTimeout;

        // 1) Processing, которые не завершились за 10 минут (воркер упал / завис)
        var stuckProcessing = await db.Translations
            .Where(t => t.Status == TranslationStatus.Processing
                        && t.StartedAt != null
                        && t.StartedAt < processingThreshold)
            .ToListAsync(ct);

        // 2) Queued, которые никто не взял за 30 минут (потеряно сообщение / RabbitMQ лежал)
        var stuckQueued = await db.Translations
            .Where(t => t.Status == TranslationStatus.Queued
                        && t.UpdatedAt < queuedThreshold)
            .ToListAsync(ct);

        var all = stuckProcessing.Concat(stuckQueued).ToList();
        if (all.Count == 0) return;

        var chapterIds = all.Select(t => t.ChapterId).ToList();
        var chapters = await db.Chapters
            .Where(c => chapterIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, ct);

        var bookIds = chapters.Values.Select(c => c.BookId).Distinct().ToList();
        var books = await db.Books
            .Where(b => bookIds.Contains(b.Id))
            .ToDictionaryAsync(b => b.Id, ct);

        var messages = new List<TranslateChapterMessage>(all.Count);

        foreach (var tr in all)
        {
            if (!chapters.TryGetValue(tr.ChapterId, out var chapter))
            {
                _log.LogWarning(
                    "Watchdog: chapter {ChapterId} not found for translation {TranslationId}",
                    tr.ChapterId, tr.Id);
                continue;
            }

            // Не реанимируем отменённые и уже переведённые главы
            if (chapter.Status is ChapterStatus.Canceled or ChapterStatus.Translated)
                continue;

            if (!books.TryGetValue(chapter.BookId, out var book)) continue;

            var originalStatus = tr.Status;

            tr.ResetForRegeneration();
            tr.MarkQueued();

            chapter.MarkQueued();

            var job = TranslationJob.Enqueue(tr.Id);
            db.TranslationJobs.Add(job);

            messages.Add(new TranslateChapterMessage(
                chapter.Id,
                tr.Id,
                job.CorrelationId,
                chapter.OriginalText,
                book.OriginalLanguage,
                tr.TargetLanguage,
                chapter.CharCount));

            _log.LogWarning(
                "Watchdog requeued {OriginalStatus} translation {TranslationId} (chapter {ChapterId})",
                originalStatus, tr.Id, chapter.Id);

            db.AuditEvents.Add(Domain.Audit.AuditEvent.Log(
                null, "Translation", tr.Id.ToString(), "translation.requeued",
                System.Text.Json.JsonSerializer.Serialize(new { status = originalStatus.ToString() })));

        }

        if (messages.Count == 0) return;

        await db.SaveChangesAsync(ct);

        var published = 0;
        foreach (var msg in messages)
        {
            try
            {
                await queue.PublishAsync(msg, ct);
                await cache.RemoveAsync($"chapter:{msg.ChapterId}:translation", ct);
                published++;
            }
            catch (Exception ex)
            {
                // Не роняем весь sweep — на следующем тике (через 30 мин) QueuedTimeout снова подхватит
                _log.LogError(ex,
                    "Watchdog failed to republish chapter {ChapterId}", msg.ChapterId);
            }
        }

        if (published > 0)
        {
            await _hub.Clients.Group("admin:queue").SendAsync("QueueChanged", ct);
        }
    }
}