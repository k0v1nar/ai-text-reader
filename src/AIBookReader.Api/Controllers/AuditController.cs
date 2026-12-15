using AIBookReader.Application.Audit.Queries.GetAuditEvents;
using AIBookReader.Contracts.Http.Audit;
using AIBookReader.Contracts.Http.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIBookReader.Api.Controllers;

/// <summary>
/// Журнал аудита: чтение событий с фильтрами (только Admin).
/// </summary>
[ApiController]
[Route("api/audit")]
[Authorize(Policy = "Admin")]
public sealed class AuditController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuditController(IMediator mediator) => _mediator = mediator;

    /// <summary>
    /// Возвращает постраничный список событий аудита.
    /// </summary>
    /// <param name="userId">Фильтр по пользователю-инициатору.</param>
    /// <param name="entityType">Фильтр по типу сущности (<c>Book</c>, <c>Chapter</c>, …).</param>
    /// <param name="entityId">Фильтр по идентификатору сущности.</param>
    /// <param name="action">Фильтр по действию (<c>book.imported</c>, <c>translation.completed</c>, …).</param>
    /// <param name="page">Номер страницы (с 1).</param>
    /// <param name="pageSize">Размер страницы.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>Страница событий аудита.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AuditEventDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<AuditEventDto>>> GetAll(
        [FromQuery] Guid? userId,
        [FromQuery] string? entityType,
        [FromQuery] Guid? entityId,
        [FromQuery] string? action,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        var result = await _mediator.Send(
            new GetAuditEventsQuery(userId, entityType, entityId, action, page, pageSize), ct);
        return Ok(result);
    }
}