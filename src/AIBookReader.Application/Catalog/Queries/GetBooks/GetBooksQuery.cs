using AIBookReader.Application.Abstractions;
using AIBookReader.Contracts.Http.Books;
using AIBookReader.Contracts.Http.Common;
using AIBookReader.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AIBookReader.Application.Catalog.Queries.GetBooks;

public sealed record GetBooksQuery(
    string? Search = null,
    string? Status = null,
    string? SortBy = "createdAt",
    bool SortDesc = true,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<BookListItemDto>>;