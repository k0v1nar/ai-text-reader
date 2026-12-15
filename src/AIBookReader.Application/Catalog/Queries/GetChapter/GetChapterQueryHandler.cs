using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Catalog.Queries.GetChapters;
using AIBookReader.Contracts.Http.Chapters;
using AIBookReader.Contracts.Http.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Catalog.Queries.GetChapter;

public sealed class GetChapterQueryHandler : IRequestHandler<GetChapterQuery, ChapterDetailsDto?>
{
    private readonly IChapterRepository _chapters;

    public GetChapterQueryHandler(IChapterRepository chapters) => _chapters = chapters;

    public async Task<ChapterDetailsDto?> Handle(GetChapterQuery request, CancellationToken ct)
    {
        var c = await _chapters.GetByIdAsync(request.ChapterId, ct);
        if (c is null || c.BookId != request.BookId) return null;

        return new ChapterDetailsDto(
            c.Id, c.BookId, c.Number, c.Title,
            c.OriginalText, c.CharCount, c.NeedsSplitting, c.Status.ToString());
    }
}
