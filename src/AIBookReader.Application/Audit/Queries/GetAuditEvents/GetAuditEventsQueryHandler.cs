using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Contracts.Http.Audit;
using AIBookReader.Contracts.Http.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Audit.Queries.GetAuditEvents;

public sealed class GetAuditEventsQueryHandler
    : IRequestHandler<GetAuditEventsQuery, PagedResult<AuditEventDto>>
{
    private const int MaxPageSize = 500;
    private readonly IAuditEventRepository _audit;

    public GetAuditEventsQueryHandler(IAuditEventRepository audit) => _audit = audit;

    public async Task<PagedResult<AuditEventDto>> Handle(
        GetAuditEventsQuery request, CancellationToken ct)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = request.PageSize <= 0 ? 50 : Math.Min(MaxPageSize, request.PageSize);

        var (items, total) = await _audit.GetPagedAsync(
            request.UserId, request.EntityType, request.EntityId,
            request.Action, page, pageSize, ct);

        var dtos = items.Select(e => new AuditEventDto(
            e.Id, e.UserId, e.EntityType, e.EntityId,
            e.Action, e.PayloadJson, e.CreatedAt)).ToList();

        return new PagedResult<AuditEventDto>(dtos, total, page, pageSize);
    }
}