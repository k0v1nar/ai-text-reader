using AIBookReader.Contracts.Http.Translations;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Translation.Queries.GetTranslationById;

public sealed record GetTranslationByIdQuery(Guid Id) : IRequest<TranslationDto?>;