using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Application.Common.Exceptions;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Translation.Commands.UpdateTranslation;

public sealed class UpdateTranslationCommandHandler : IRequestHandler<UpdateTranslationCommand, Unit>
{
    private readonly ITranslationRepository _translations;
    private readonly ICacheService _cache;
    private readonly IAuditLogger _audit;

    public UpdateTranslationCommandHandler(
        ITranslationRepository translations, ICacheService cache, IAuditLogger audit)
    {
        _translations = translations;
        _cache = cache;
        _audit = audit;
    }

    public async Task<Unit> Handle(UpdateTranslationCommand request, CancellationToken ct)
    {
        var tr = await _translations.GetByIdAsync(request.Id, ct)
            ?? throw new NotFoundException($"Translation {request.Id} not found.");

        tr.EditTranslatedText(request.TranslatedText);
        await _translations.UpdateAsync(tr, ct);
        await _cache.RemoveAsync($"chapter:{tr.ChapterId}:translation", ct);

        await _audit.LogAsync("Translation", request.Id.ToString(), "translation.edited", ct: ct);
        return Unit.Value;
    }
}