using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Contracts.Http.Queue;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Queue.Queries.GetBookQueue;

public sealed class GetBookQueueQueryHandler : IRequestHandler<GetBookQueueQuery, QueueBookDto?>
{
    private readonly IBookRepository _books;
    private readonly ITranslationRepository _translations;

    public GetBookQueueQueryHandler(IBookRepository books, ITranslationRepository translations)
    {
        _books = books;
        _translations = translations;
    }

    public async Task<QueueBookDto?> Handle(GetBookQueueQuery request, CancellationToken ct)
    {
        var book = await _books.GetByIdWithChaptersAsync(request.BookId, ct);
        if (book is null) return null;

        var chapterIds = book.Chapters.Select(c => c.Id).ToList();
        var translations = await _translations.GetByChapterIdsAsync(chapterIds, ct);
        var byChapter = translations.ToDictionary(t => t.ChapterId);

        var chapters = book.Chapters
            .OrderBy(c => c.Number)
            .Select(c =>
            {
                byChapter.TryGetValue(c.Id, out var t);
                return new QueueChapterDto(
                    c.Id, c.Number, c.Title, c.Status.ToString(),
                    t?.Id, t?.Status.ToString(), t?.AttemptCount,
                    t?.ErrorMessage, t?.StartedAt, t?.CompletedAt);
            })
            .ToList();

        return new QueueBookDto(book.Id, book.Status.ToString(), book.TotalChapters, chapters);
    }
}