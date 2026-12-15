using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Application.Common.Exceptions;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Translation.Commands.CancelChapter;

public sealed class CancelChapterCommandHandler : IRequestHandler<CancelChapterCommand, Unit>
{
    private readonly IChapterRepository _chapters;
    private readonly ITranslationRepository _translations;
    private readonly IBookRepository _books;
    private readonly ICacheService _cache;
    private readonly IAuditLogger _audit;

    public CancelChapterCommandHandler(
        IChapterRepository chapters, ITranslationRepository translations,
        IBookRepository books, ICacheService cache, IAuditLogger audit)
    {
        _chapters = chapters;
        _translations = translations;
        _books = books;
        _cache = cache;
        _audit = audit;
    }

    public async Task<Unit> Handle(CancelChapterCommand request, CancellationToken ct)
    {
        var chapter = await _chapters.GetByIdAsync(request.ChapterId, ct)
            ?? throw new NotFoundException($"Chapter {request.ChapterId} not found.");

        var translation = await _translations.GetByChapterIdAsync(request.ChapterId, ct);
        if (translation is not null)
        {
            translation.Cancel();
            await _translations.UpdateAsync(translation, ct);
        }

        chapter.MarkCanceled();
        await _chapters.UpdateAsync(chapter, ct);

        var book = await _books.GetByIdWithChaptersAsync(chapter.BookId, ct);
        if (book is not null)
        {
            book.RecalcStatus();
            await _books.UpdateAsync(book, ct);
        }

        await _cache.RemoveAsync($"chapter:{request.ChapterId}:translation", ct);
        await _audit.LogAsync("Chapter", request.ChapterId.ToString(), "translation.canceled", ct: ct);
        return Unit.Value;
    }
}

