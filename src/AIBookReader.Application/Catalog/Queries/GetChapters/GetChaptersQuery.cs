using AIBookReader.Contracts.Http.Chapters;
using AIBookReader.Contracts.Http.Common;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Catalog.Queries.GetChapters;

public sealed record GetChaptersQuery(
    Guid BookId,
    string? Search = null,
    string? Status = null,
    int Page = 1,
    int PageSize = 50) : IRequest<PagedResult<ChapterSummaryDto>>;
