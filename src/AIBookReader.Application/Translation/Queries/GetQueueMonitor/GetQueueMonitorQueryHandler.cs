using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Contracts.Http.Common;
using AIBookReader.Contracts.Http.Queue;
using AIBookReader.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Translation.Queries.GetQueueMonitor;

public sealed class GetQueueMonitorQueryHandler
    : IRequestHandler<GetQueueMonitorQuery, PagedResult<QueueMonitorItemDto>>
{
    private const int MaxPageSize = 200;
    private readonly IChapterRepository _chapters;

    public GetQueueMonitorQueryHandler(IChapterRepository chapters) => _chapters = chapters;

    public async Task<PagedResult<QueueMonitorItemDto>> Handle(
        GetQueueMonitorQuery request, CancellationToken ct)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = request.PageSize <= 0 ? 50 : Math.Min(MaxPageSize, request.PageSize);

        var (items, total) = await _chapters.GetPagedAsync(
            request.Status, request.BookId, request.Search, page, pageSize, ct);

        var dtos = items.Select(c => new QueueMonitorItemDto(
            c.Id, c.BookId, c.Number, c.Title,
            c.Status.ToString(), c.CharCount, c.UpdatedAt)).ToList();

        return new PagedResult<QueueMonitorItemDto>(dtos, total, page, pageSize);
    }
}