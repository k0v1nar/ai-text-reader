using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Application.Common.Exceptions;
using AIBookReader.Contracts;
using AIBookReader.Domain;
using AIBookReader.Domain.Catalog;
using AIBookReader.Domain.Translation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TranslationEntity = AIBookReader.Domain.Translation.Translation;

namespace AIBookReader.Application.Translation.Commands.StartTranslation;

public sealed class StartTranslationCommandHandler : IRequestHandler<StartTranslationCommand, int>
{
    private readonly IBookRepository _books;
    private readonly ITranslationRepository _translations;
    private readonly ITranslationJobRepository _jobs;
    private readonly ITranslationQueue _queue;
    private readonly IChapterRepository _chapters;
    private readonly ICacheService _cache;
    private readonly IAuditLogger _audit;

    public StartTranslationCommandHandler(
        IBookRepository books, ITranslationRepository translations, IChapterRepository chapters,
        ITranslationJobRepository jobs, ITranslationQueue queue,
        ICacheService cache, IAuditLogger audit)
    {
        _books = books;
        _translations = translations;
        _jobs = jobs;
        _queue = queue;
        _cache = cache;
        _audit = audit;
        _chapters = chapters;
    }

    public async Task<int> Handle(StartTranslationCommand request, CancellationToken ct)
    {
        var book = await _books.GetByIdWithChaptersAsync(request.BookId, ct)
            ?? throw new NotFoundException($"Book {request.BookId} not found.");

        if (book.Chapters.Count == 0) return 0;

        var chapterIds = book.Chapters.Select(c => c.Id).ToList();
        var existing = await _translations.GetByChapterIdsAsync(chapterIds, ct);
        var byChapter = existing.ToDictionary(t => t.ChapterId);

        var messages = new List<TranslateChapterMessage>();
        var cacheKeys = new List<string>();

        foreach (var chapter in book.Chapters.OrderBy(c => c.Number))
        {
            byChapter.TryGetValue(chapter.Id, out var tr);

            if (tr is not null
                && tr.Status is TranslationStatus.Queued or TranslationStatus.Processing)
                continue;

            if (tr?.Status == TranslationStatus.Completed && !request.Force)
                continue;

            chapter.MarkQueued();
            await _chapters.UpdateAsync(chapter, ct);

            TranslationEntity translation;
            if (tr is not null)
            {
                tr.ResetForRegeneration();
                tr.MarkQueued();
                await _translations.UpdateAsync(tr, ct);
                translation = tr;
            }
            else
            {
                translation = TranslationEntity.Create(chapter.Id, book.TargetLanguage);
                translation.MarkQueued();
                await _translations.AddAsync(translation, ct);
            }

            var job = TranslationJob.Enqueue(translation.Id);
            await _jobs.AddAsync(job, ct);

            messages.Add(new TranslateChapterMessage(
                chapter.Id, translation.Id, job.CorrelationId,
                chapter.OriginalText, book.OriginalLanguage, book.TargetLanguage, chapter.CharCount));

            cacheKeys.Add($"chapter:{chapter.Id}:translation");
        }

        if (messages.Count == 0) return 0;

        book.StartTranslation();
        await _books.UpdateAsync(book, ct);

        foreach (var msg in messages)
            await _queue.PublishAsync(msg, ct);

        foreach (var key in cacheKeys)
            await _cache.RemoveAsync(key, ct);

        await _audit.LogAsync("Book", book.Id.ToString(), "translation.started",
            payloadJson: System.Text.Json.JsonSerializer.Serialize(new { enqueued = messages.Count }),
            ct: ct);

        return messages.Count;
    }
}