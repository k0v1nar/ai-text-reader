using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Contracts.Http.Translations;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Translation.Queries.GetTranslationById;

public sealed class GetTranslationByIdQueryHandler : IRequestHandler<GetTranslationByIdQuery, TranslationDto?>
{
    private readonly ITranslationRepository _translations;

    public GetTranslationByIdQueryHandler(ITranslationRepository translations) => _translations = translations;

    public async Task<TranslationDto?> Handle(GetTranslationByIdQuery request, CancellationToken ct)
    {
        var tr = await _translations.GetByIdAsync(request.Id, ct);
        if (tr is null) return null;

        return new TranslationDto(
            tr.Id, tr.ChapterId, tr.TargetLanguage,
            tr.Status.ToString(), tr.TranslatedText,
            tr.ModelName, tr.PromptVersion,
            tr.AttemptCount, tr.ErrorMessage,
            tr.StartedAt, tr.CompletedAt);
    }
}