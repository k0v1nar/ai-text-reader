using AIBookReader.Contracts.Http.Books;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Catalog.Queries.GetBookById;

public sealed record GetBookByIdQuery(Guid Id) : IRequest<BookDetailsDto?>;
