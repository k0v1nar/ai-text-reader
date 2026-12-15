using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Catalog.Commands.DeleteChapter;
public sealed record DeleteChapterCommand(Guid BookId, Guid ChapterId) : IRequest<Unit>;