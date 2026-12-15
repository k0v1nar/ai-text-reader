using AIBookReader.Application.Translation.Commands.DeleteTranslation;
using AIBookReader.Application.Translation.Commands.UpdateTranslation;
using AIBookReader.Application.Translation.Queries.GetTranslationById;
using AIBookReader.Contracts.Http.Translations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIBookReader.Api.Controllers;

/// <summary>
/// Прямой доступ к переводу по его идентификатору: чтение, правка, удаление.
/// </summary>
[ApiController]
[Route("api/translations")]
[Authorize]
public sealed class TranslationsController : ControllerBase
{
    private readonly IMediator _mediator;

    public TranslationsController(IMediator mediator) => _mediator = mediator;

    /// <summary>
    /// Возвращает перевод по идентификатору.
    /// </summary>
    /// <param name="id">Идентификатор перевода.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>Перевод или 404.</returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TranslationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TranslationDto>> GetById(Guid id, CancellationToken ct)
    {
        var dto = await _mediator.Send(new GetTranslationByIdQuery(id), ct);
        return dto is null ? NotFound() : Ok(dto);
    }

    /// <summary>
    /// Ручная правка переведённого текста администратором.
    /// </summary>
    /// <param name="id">Идентификатор перевода.</param>
    /// <param name="request">Новый текст перевода.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>204 при успехе.</returns>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTranslationRequest request, CancellationToken ct)
    {
        await _mediator.Send(new UpdateTranslationCommand(id, request.TranslatedText), ct);
        return NoContent();
    }

    /// <summary>
    /// Удаляет перевод.
    /// </summary>
    /// <param name="id">Идентификатор перевода.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>204 при успехе.</returns>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new DeleteTranslationCommand(id), ct);
        return NoContent();
    }
}