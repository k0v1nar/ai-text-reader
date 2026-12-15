using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Contracts.Http.Chapters;
using AIBookReader.Contracts.Http.Common;
using AIBookReader.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Catalog.Queries.GetChapters;

public sealed class GetChaptersQueryHandler
    : IRequestHandler<GetChaptersQuery, PagedResult<ChapterSummaryDto>>
{
    private const int MaxPageSize = 500;
    private readonly IChapterRepository _chapters;

    public GetChaptersQueryHandler(IChapterRepository chapters) => _chapters = chapters;

    public async Task<PagedResult<ChapterSummaryDto>> Handle(
        GetChaptersQuery request, CancellationToken ct)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = request.PageSize <= 0 ? 50 : Math.Min(MaxPageSize, request.PageSize);

        var (items, total) = await _chapters.GetPagedByBookAsync(
            request.BookId, request.Search, request.Status, page, pageSize, ct);

        var dtos = items.Select(c => new ChapterSummaryDto(
            c.Id, c.Number, c.Title, c.CharCount, c.NeedsSplitting, c.Status.ToString()))
            .ToList();

        return new PagedResult<ChapterSummaryDto>(dtos, total, page, pageSize);
    }
}
