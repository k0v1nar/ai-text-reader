using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Catalog.Commands.UpdateBook;

public sealed record UpdateBookCommand(
    Guid Id, string Title, string? Author, string OriginalLanguage, string TargetLanguage)
    : IRequest<Unit>;