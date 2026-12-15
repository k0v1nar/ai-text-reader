using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Translation.Commands.RetryChapter;

public sealed record RetryChapterCommand(Guid ChapterId) : IRequest<Unit>;