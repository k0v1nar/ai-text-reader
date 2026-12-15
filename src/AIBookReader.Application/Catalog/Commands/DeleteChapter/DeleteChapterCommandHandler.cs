using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Application.Common.Exceptions;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Catalog.Commands.DeleteChapter;

public sealed class DeleteChapterCommandHandler : IRequestHandler<DeleteChapterCommand, Unit>
{
    private readonly IChapterRepository _chapters;
    private readonly IBookRepository _books;
    private readonly ICacheService _cache;
    private readonly IAuditLogger _audit;

    public DeleteChapterCommandHandler(
        IChapterRepository chapters, IBookRepository books,
        ICacheService cache, IAuditLogger audit)
    {
        _chapters = chapters;
        _books = books;
        _cache = cache;
        _audit = audit;
    }

    public async Task<Unit> Handle(DeleteChapterCommand request, CancellationToken ct)
    {
        var chapter = await _chapters.GetByIdAsync(request.ChapterId, ct);
        if (chapter is null || chapter.BookId != request.BookId)
            throw new NotFoundException($"Chapter {request.ChapterId} not found.");

        var deleted = await _chapters.DeleteAsync(request.ChapterId, ct);
        if (!deleted) throw new NotFoundException($"Chapter {request.ChapterId} not found.");

        var book = await _books.GetByIdWithChaptersAsync(request.BookId, ct);
        if (book is not null)
        {
            book.RecalcStatus();
            await _books.UpdateAsync(book, ct);
        }

        await _cache.RemoveAsync($"chapter:{request.ChapterId}:translation", ct);
        await _audit.LogAsync("Chapter", request.ChapterId.ToString(), "chapter.deleted", ct: ct);
        return Unit.Value;
    }
}