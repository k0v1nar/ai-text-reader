using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Catalog.Commands.UpdateChapter;

public sealed record UpdateChapterCommand(
    Guid BookId, Guid ChapterId, string? Title, string OriginalText) : IRequest<Unit>;