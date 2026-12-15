using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Translation.Commands.DeleteTranslation;

public sealed record DeleteTranslationCommand(Guid Id) : IRequest<Unit>;