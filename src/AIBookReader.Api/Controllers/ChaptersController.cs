using AIBookReader.Application.Catalog.Commands.DeleteChapter;
using AIBookReader.Application.Catalog.Commands.UpdateChapter;
using AIBookReader.Application.Catalog.Queries.GetChapter;
using AIBookReader.Application.Catalog.Queries.GetChapters;
using AIBookReader.Application.Translation.Queries.GetTranslation;
using AIBookReader.Contracts.Http.Chapters;
using AIBookReader.Contracts.Http.Common;
using AIBookReader.Contracts.Http.Translations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIBookReader.Api.Controllers;

/// <summary>
/// Главы книги: чтение, редактирование, удаление, получение перевода.
/// </summary>
[ApiController]
[Authorize]
public sealed class ChaptersController : ControllerBase
{
    private readonly IMediator _mediator;

    public ChaptersController(IMediator mediator) => _mediator = mediator;

    /// <summary>
    /// Возвращает постраничный список глав книги.
    /// </summary>
    /// <param name="bookId">Идентификатор книги.</param>
    /// <param name="search">Поиск по названию главы.</param>
    /// <param name="status">Фильтр по статусу (<c>ChapterStatus</c>).</param>
    /// <param name="page">Номер страницы (с 1).</param>
    /// <param name="pageSize">Размер страницы.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>Страница глав.</returns>
    [HttpGet("/api/books/{bookId:guid}/chapters")]
    [ProducesResponseType(typeof(PagedResult<ChapterSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ChapterSummaryDto>>> GetChapters(
        Guid bookId,
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default) =>
        Ok(await _mediator.Send(new GetChaptersQuery(bookId, search, status, page, pageSize), ct));

    /// <summary>
    /// Возвращает полное содержимое главы.
    /// </summary>
    /// <param name="bookId">Идентификатор книги.</param>
    /// <param name="chapterId">Идентификатор главы.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>Детали главы или 404.</returns>
    [HttpGet("/api/books/{bookId:guid}/chapters/{chapterId:guid}")]
    [ProducesResponseType(typeof(ChapterDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ChapterDetailsDto>> GetChapter(
        Guid bookId, Guid chapterId, CancellationToken ct)
    {
        var dto = await _mediator.Send(new GetChapterQuery(bookId, chapterId), ct);
        return dto is null ? NotFound() : Ok(dto);
    }

    /// <summary>
    /// Обновляет заголовок и/или текст оригинала главы.
    /// </summary>
    /// <param name="bookId">Идентификатор книги.</param>
    /// <param name="chapterId">Идентификатор главы.</param>
    /// <param name="request">Новые поля главы.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>204 при успехе.</returns>
    [HttpPut("/api/books/{bookId:guid}/chapters/{chapterId:guid}")]
    [Authorize(Policy = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateChapter(
        Guid bookId, Guid chapterId, [FromBody] UpdateChapterRequest request, CancellationToken ct)
    {
        await _mediator.Send(new UpdateChapterCommand(bookId, chapterId, request.Title, request.OriginalText), ct);
        return NoContent();
    }

    /// <summary>
    /// Удаляет главу и её перевод.
    /// </summary>
    /// <param name="bookId">Идентификатор книги.</param>
    /// <param name="chapterId">Идентификатор главы.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>204 при успехе.</returns>
    [HttpDelete("/api/books/{bookId:guid}/chapters/{chapterId:guid}")]
    [Authorize(Policy = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteChapter(Guid bookId, Guid chapterId, CancellationToken ct)
    {
        await _mediator.Send(new DeleteChapterCommand(bookId, chapterId), ct);
        return NoContent();
    }

    /// <summary>
    /// Возвращает перевод главы (если он был запрошен).
    /// </summary>
    /// <param name="chapterId">Идентификатор главы.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>Перевод или 404, если ещё не запрашивался.</returns>
    [HttpGet("/api/books/chapters/{chapterId:guid}/translation")]
    [ProducesResponseType(typeof(TranslationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TranslationDto>> GetTranslation(Guid chapterId, CancellationToken ct)
    {
        var dto = await _mediator.Send(new GetTranslationQuery(chapterId), ct);
        return dto is null ? NotFound() : Ok(dto);
    }
}