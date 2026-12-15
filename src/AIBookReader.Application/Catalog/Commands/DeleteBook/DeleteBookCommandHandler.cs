using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Application.Common.Exceptions;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Catalog.Commands.DeleteBook;

public sealed class DeleteBookCommandHandler : IRequestHandler<DeleteBookCommand, Unit>
{
    private readonly IBookRepository _books;
    private readonly ITranslationRepository _translations;
    private readonly ICacheService _cache;
    private readonly IAuditLogger _audit;

    public DeleteBookCommandHandler(
        IBookRepository books, ITranslationRepository translations,
        ICacheService cache, IAuditLogger audit)
    {
        _books = books;
        _translations = translations;
        _cache = cache;
        _audit = audit;
    }

    public async Task<Unit> Handle(DeleteBookCommand request, CancellationToken ct)
    {
        var book = await _books.GetByIdWithChaptersAsync(request.Id, ct)
            ?? throw new NotFoundException($"Book {request.Id} not found.");

        var chapterIds = book.Chapters.Select(c => c.Id).ToList();

        if (chapterIds.Count > 0)
        {
            var translations = await _translations.GetByChapterIdsAsync(chapterIds, ct);
            var translationIds = translations.Select(t => t.Id).ToList();
            if (translationIds.Count > 0)
                await _translations.DeleteRangeAsync(translationIds, ct);
        }

        await _books.DeleteAsync(request.Id, ct);

        foreach (var cid in chapterIds)
            await _cache.RemoveAsync($"chapter:{cid}:translation", ct);

        await _audit.LogAsync("Book", request.Id.ToString(), "book.deleted",
            payloadJson: System.Text.Json.JsonSerializer.Serialize(new { title = book.Title }), ct: ct);
        return Unit.Value;
    }
}
