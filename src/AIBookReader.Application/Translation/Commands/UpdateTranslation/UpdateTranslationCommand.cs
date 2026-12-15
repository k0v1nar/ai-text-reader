using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Translation.Commands.UpdateTranslation;

public sealed record UpdateTranslationCommand(Guid Id, string TranslatedText) : IRequest<Unit>;