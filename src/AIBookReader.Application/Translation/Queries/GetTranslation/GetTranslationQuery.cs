using AIBookReader.Contracts.Http.Translations;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Translation.Queries.GetTranslation;

public sealed record GetTranslationQuery(Guid ChapterId) : IRequest<TranslationDto?>;