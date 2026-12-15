using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Application.Common.Exceptions;
using AIBookReader.Contracts;
using AIBookReader.Domain.Translation;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;
using TranslationEntity = AIBookReader.Domain.Translation.Translation;

namespace AIBookReader.Application.Translation.Commands.RetryChapter;

public sealed class RetryChapterCommandHandler : IRequestHandler<RetryChapterCommand, Unit>
{
    private readonly IChapterRepository _chapters;
    private readonly IBookRepository _books;
    private readonly ITranslationRepository _translations;
    private readonly ITranslationJobRepository _jobs;
    private readonly ITranslationQueue _queue;
    private readonly ICacheService _cache;
    private readonly IAuditLogger _audit;

    public RetryChapterCommandHandler(
        IChapterRepository chapters, IBookRepository books,
        ITranslationRepository translations, ITranslationJobRepository jobs,
        ITranslationQueue queue, ICacheService cache, IAuditLogger audit)
    {
        _chapters = chapters;
        _books = books;
        _translations = translations;
        _jobs = jobs;
        _queue = queue;
        _cache = cache;
        _audit = audit;
    }

    public async Task<Unit> Handle(RetryChapterCommand request, CancellationToken ct)
    {
        var chapter = await _chapters.GetByIdAsync(request.ChapterId, ct)
            ?? throw new NotFoundException($"Chapter {request.ChapterId} not found.");

        var book = await _books.GetByIdWithChaptersAsync(chapter.BookId, ct)
            ?? throw new NotFoundException($"Book {chapter.BookId} not found.");

        var translation = await _translations.GetByChapterIdAsync(request.ChapterId, ct);
        if (translation is null)
        {
            translation = TranslationEntity.Create(request.ChapterId, book.TargetLanguage);
            translation.MarkQueued();
            await _translations.AddAsync(translation, ct);
        }
        else
        {
            translation.ResetForRegeneration();
            translation.MarkQueued();
            await _translations.UpdateAsync(translation, ct);
        }

        chapter.MarkQueued();
        await _chapters.UpdateAsync(chapter, ct);

        var job = TranslationJob.Enqueue(translation.Id);
        await _jobs.AddAsync(job, ct);

        await _queue.PublishAsync(new TranslateChapterMessage(
            chapter.Id, translation.Id, job.CorrelationId,
            chapter.OriginalText, book.OriginalLanguage, book.TargetLanguage, chapter.CharCount), ct);

        await _cache.RemoveAsync($"chapter:{request.ChapterId}:translation", ct);

        book.RecalcStatus();
        await _books.UpdateAsync(book, ct);

        await _audit.LogAsync("Translation", translation.Id.ToString(), "translation.retried", ct: ct);
        return Unit.Value;
    }
}
