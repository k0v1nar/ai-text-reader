using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Application.Common.Exceptions;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Catalog.Commands.UpdateChapter;

public sealed class UpdateChapterCommandHandler : IRequestHandler<UpdateChapterCommand, Unit>
{
    private readonly IChapterRepository _chapters;
    private readonly ICacheService _cache;
    private readonly IAuditLogger _audit;

    public UpdateChapterCommandHandler(
        IChapterRepository chapters, ICacheService cache, IAuditLogger audit)
    {
        _chapters = chapters;
        _cache = cache;
        _audit = audit;
    }

    public async Task<Unit> Handle(UpdateChapterCommand request, CancellationToken ct)
    {
        var chapter = await _chapters.GetByIdAsync(request.ChapterId, ct);
        if (chapter is null || chapter.BookId != request.BookId)
            throw new NotFoundException($"Chapter {request.ChapterId} not found in book {request.BookId}.");

        chapter.Update(request.Title, request.OriginalText);
        await _chapters.UpdateAsync(chapter, ct);
        await _cache.RemoveAsync($"chapter:{request.ChapterId}:translation", ct);

        await _audit.LogAsync("Chapter", request.ChapterId.ToString(), "chapter.updated", ct: ct);
        return Unit.Value;
    }
}