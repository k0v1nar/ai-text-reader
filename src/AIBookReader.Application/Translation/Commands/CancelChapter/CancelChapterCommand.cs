using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Translation.Commands.CancelChapter;

public sealed record CancelChapterCommand(Guid ChapterId) : IRequest<Unit>;