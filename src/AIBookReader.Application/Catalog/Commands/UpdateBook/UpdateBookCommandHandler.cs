using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Application.Common.Exceptions;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Catalog.Commands.UpdateBook;

public sealed class UpdateBookCommandHandler : IRequestHandler<UpdateBookCommand, Unit>
{
    private readonly IBookRepository _books;
    private readonly IAuditLogger _audit;

    public UpdateBookCommandHandler(IBookRepository books, IAuditLogger audit)
    {
        _books = books;
        _audit = audit;
    }

    public async Task<Unit> Handle(UpdateBookCommand request, CancellationToken ct)
    {
        var book = await _books.GetByIdAsync(request.Id, ct)
            ?? throw new NotFoundException($"Book {request.Id} not found.");

        book.Update(request.Title, request.Author, request.OriginalLanguage, request.TargetLanguage);
        await _books.UpdateAsync(book, ct);

        await _audit.LogAsync("Book", request.Id.ToString(), "book.updated", ct: ct);
        return Unit.Value;
    }
}