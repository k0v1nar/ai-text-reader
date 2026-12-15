using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Contracts.Http.Translations;
using AIBookReader.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Translation.Queries.GetTranslation;

public sealed class GetTranslationQueryHandler : IRequestHandler<GetTranslationQuery, TranslationDto?>
{
    private readonly ITranslationRepository _translations;
    private readonly ICacheService _cache;

    public GetTranslationQueryHandler(ITranslationRepository translations, ICacheService cache)
    {
        _translations = translations;
        _cache = cache;
    }

    public async Task<TranslationDto?> Handle(GetTranslationQuery request, CancellationToken ct)
    {
        var key = $"chapter:{request.ChapterId}:translation";

        var cached = await _cache.GetAsync<TranslationDto>(key, ct);
        if (cached is not null) return cached;

        var tr = await _translations.GetByChapterIdAsync(request.ChapterId, ct);
        if (tr is null) return null;

        var dto = new TranslationDto(
            tr.Id, tr.ChapterId, tr.TargetLanguage,
            tr.Status.ToString(), tr.TranslatedText,
            tr.ModelName, tr.PromptVersion,
            tr.AttemptCount, tr.ErrorMessage,
            tr.StartedAt, tr.CompletedAt);

        if (tr.Status == TranslationStatus.Completed)
            await _cache.SetAsync(key, dto, TimeSpan.FromMinutes(5), ct);

        return dto;
    }
}