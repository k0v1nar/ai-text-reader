using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Contracts.Http.Books;
using AIBookReader.Contracts.Http.Common;
using AIBookReader.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Catalog.Queries.GetBooks;

public sealed class GetBooksQueryHandler : IRequestHandler<GetBooksQuery, PagedResult<BookListItemDto>>
{
    private const int MaxPageSize = 200;
    private readonly IBookRepository _books;

    public GetBooksQueryHandler(IBookRepository books) => _books = books;

    public async Task<PagedResult<BookListItemDto>> Handle(GetBooksQuery request, CancellationToken ct)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = request.PageSize <= 0 ? 20 : Math.Min(MaxPageSize, request.PageSize);

        var (items, total) = await _books.GetPagedAsync(
            request.Search, request.Status,
            request.SortBy ?? "createdAt", request.SortDesc,
            page, pageSize, ct);

        var dtos = items.Select(b => new BookListItemDto(
            b.Id, b.Title, b.Author,
            b.OriginalLanguage, b.TargetLanguage,
            b.SourceFormat.ToString(), b.Status.ToString(),
            b.TotalChapters, b.CreatedAt)).ToList();

        return new PagedResult<BookListItemDto>(dtos, total, page, pageSize);
    }
}