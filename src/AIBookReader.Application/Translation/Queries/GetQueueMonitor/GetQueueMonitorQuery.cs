using AIBookReader.Contracts.Http.Common;
using AIBookReader.Contracts.Http.Queue;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Translation.Queries.GetQueueMonitor;

public sealed record GetQueueMonitorQuery(
    string? Status = null,
    Guid? BookId = null,
    string? Search = null,
    int Page = 1,
    int PageSize = 50) : IRequest<PagedResult<QueueMonitorItemDto>>;