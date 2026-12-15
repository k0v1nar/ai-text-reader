using AIBookReader.Contracts.Http.Audit;
using AIBookReader.Contracts.Http.Common;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Audit.Queries.GetAuditEvents;

public sealed record GetAuditEventsQuery(
    Guid? UserId = null,
    string? EntityType = null,
    Guid? EntityId = null,
    string? Action = null,
    int Page = 1,
    int PageSize = 50) : IRequest<PagedResult<AuditEventDto>>;

