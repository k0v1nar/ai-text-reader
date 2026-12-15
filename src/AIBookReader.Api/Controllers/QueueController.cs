using AIBookReader.Application.Queue.Queries.GetBookQueue;
using AIBookReader.Application.Translation.Commands.CancelChapter;
using AIBookReader.Application.Translation.Commands.RetryChapter;
using AIBookReader.Application.Translation.Queries.GetQueueMonitor;
using AIBookReader.Contracts.Http.Common;
using AIBookReader.Contracts.Http.Queue;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIBookReader.Api.Controllers;

/// <summary>
/// Мониторинг и управление очередью перевода (только Admin).
/// </summary>
[ApiController]
[Route("api/queue")]
[Authorize(Policy = "Admin")]
public sealed class QueueController : ControllerBase
{
    private readonly IMediator _mediator;

    public QueueController(IMediator mediator) => _mediator = mediator;

    /// <summary>
    /// Возвращает постраничный срез очереди перевода с фильтрами.
    /// </summary>
    /// <param name="status">Фильтр по статусу главы (<c>ChapterStatus</c>).</param>
    /// <param name="bookId">Фильтр по книге.</param>
    /// <param name="search">Поиск по названию главы/тексту ошибки.</param>
    /// <param name="page">Номер страницы (с 1).</param>
    /// <param name="pageSize">Размер страницы.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>Страница элементов очереди.</returns>
    [HttpGet("monitor")]
    [ProducesResponseType(typeof(PagedResult<QueueMonitorItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<QueueMonitorItemDto>>> Monitor(
        [FromQuery] string? status,
        [FromQuery] Guid? bookId,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default) =>
        Ok(await _mediator.Send(new GetQueueMonitorQuery(status, bookId, search, page, pageSize), ct));

    /// <summary>
    /// Возвращает состояние очереди по конкретной книге.
    /// </summary>
    /// <param name="bookId">Идентификатор книги.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>Состояние или 404.</returns>
    [HttpGet("books/{bookId:guid}")]
    [ProducesResponseType(typeof(QueueBookDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<QueueBookDto>> GetBookQueue(Guid bookId, CancellationToken ct)
    {
        var dto = await _mediator.Send(new GetBookQueueQuery(bookId), ct);
        return dto is null ? NotFound() : Ok(dto);
    }

    /// <summary>
    /// Повторно ставит главу в очередь (сбрасывает AttemptCount).
    /// </summary>
    /// <param name="chapterId">Идентификатор главы.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>202 при успехе.</returns>
    [HttpPost("chapters/{chapterId:guid}/retry")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Retry(Guid chapterId, CancellationToken ct)
    {
        await _mediator.Send(new RetryChapterCommand(chapterId), ct);
        return Accepted();
    }

    /// <summary>
    /// Отменяет перевод главы.
    /// </summary>
    /// <param name="chapterId">Идентификатор главы.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>204 при успехе.</returns>
    [HttpPost("chapters/{chapterId:guid}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid chapterId, CancellationToken ct)
    {
        await _mediator.Send(new CancelChapterCommand(chapterId), ct);
        return NoContent();
    }
}