using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Application.Common.Exceptions;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Translation.Commands.DeleteTranslation;

public sealed class DeleteTranslationCommandHandler : IRequestHandler<DeleteTranslationCommand, Unit>
{
    private readonly ITranslationRepository _translations;
    private readonly IChapterRepository _chapters;
    private readonly IBookRepository _books;
    private readonly ICacheService _cache;
    private readonly IAuditLogger _audit;

    public DeleteTranslationCommandHandler(
        ITranslationRepository translations, IChapterRepository chapters,
        IBookRepository books, ICacheService cache, IAuditLogger audit)
    {
        _translations = translations;
        _chapters = chapters;
        _books = books;
        _cache = cache;
        _audit = audit;
    }

    public async Task<Unit> Handle(DeleteTranslationCommand request, CancellationToken ct)
    {
        var tr = await _translations.GetByIdAsync(request.Id, ct)
            ?? throw new NotFoundException($"Translation {request.Id} not found.");

        var chapter = await _chapters.GetByIdAsync(tr.ChapterId, ct);

        var deleted = await _translations.DeleteAsync(request.Id, ct);
        if (!deleted) throw new NotFoundException($"Translation {request.Id} not found.");

        if (chapter is not null)
        {
            chapter.ResetToImported();
            await _chapters.UpdateAsync(chapter, ct);

            var book = await _books.GetByIdWithChaptersAsync(chapter.BookId, ct);
            if (book is not null)
            {
                book.RecalcStatus();
                await _books.UpdateAsync(book, ct);
            }
        }

        await _cache.RemoveAsync($"chapter:{tr.ChapterId}:translation", ct);
        await _audit.LogAsync("Translation", request.Id.ToString(), "translation.deleted", ct: ct);
        return Unit.Value;
    }
}

