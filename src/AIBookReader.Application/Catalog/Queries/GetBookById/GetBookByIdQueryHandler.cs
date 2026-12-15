using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Contracts.Http.Books;
using AIBookReader.Contracts.Http.Chapters;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Catalog.Queries.GetBookById;

public sealed class GetBookByIdQueryHandler : IRequestHandler<GetBookByIdQuery, BookDetailsDto?>
{
    private const int MaxChaptersInDetails = 500;
    private readonly IBookRepository _books;

    public GetBookByIdQueryHandler(IBookRepository books) => _books = books;

    public async Task<BookDetailsDto?> Handle(GetBookByIdQuery request, CancellationToken ct)
    {
        var book = await _books.GetByIdWithChaptersAsync(request.Id, ct);
        if (book is null) return null;

        var chapters = book.Chapters
            .OrderBy(c => c.Number)
            .Take(MaxChaptersInDetails)
            .Select(c => new ChapterSummaryDto(
                c.Id, c.Number, c.Title, c.CharCount, c.NeedsSplitting, c.Status.ToString()))
            .ToList();

        return new BookDetailsDto(
            book.Id, book.Title, book.Author,
            book.OriginalLanguage, book.TargetLanguage,
            book.SourceFormat.ToString(), book.Status.ToString(),
            book.TotalChapters, chapters);
    }
}