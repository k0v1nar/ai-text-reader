using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Catalog.Commands.DeleteBook;

public sealed record DeleteBookCommand(Guid Id) : IRequest<Unit>;