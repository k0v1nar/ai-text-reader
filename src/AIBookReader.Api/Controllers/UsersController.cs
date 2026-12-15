using AIBookReader.Application.Users.Commands.CreateUser;
using AIBookReader.Application.Users.Commands.DeleteUser;
using AIBookReader.Application.Users.Commands.UpdateUser;
using AIBookReader.Application.Users.Queries.GetUserById;
using AIBookReader.Application.Users.Queries.GetUsers;
using AIBookReader.Contracts.Http.Common;
using AIBookReader.Contracts.Http.Users;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIBookReader.Api.Controllers;

/// <summary>
/// Управление пользователями (только Admin).
/// </summary>
[ApiController]
[Route("api/users")]
[Authorize(Policy = "Admin")]
public sealed class UsersController : ControllerBase
{
    private readonly IMediator _mediator;

    public UsersController(IMediator mediator) => _mediator = mediator;

    /// <summary>
    /// Возвращает постраничный список пользователей.
    /// </summary>
    /// <param name="search">Поиск по имени.</param>
    /// <param name="role">Фильтр по роли (<c>Admin</c> / <c>Reader</c>).</param>
    /// <param name="page">Номер страницы (с 1).</param>
    /// <param name="pageSize">Размер страницы.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>Страница пользователей.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<UserDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<UserDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] string? role,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await _mediator.Send(new GetUsersQuery(search, role, page, pageSize), ct));

    /// <summary>
    /// Возвращает пользователя по идентификатору.
    /// </summary>
    /// <param name="id">Идентификатор пользователя.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>Пользователь или 404.</returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDto>> GetById(Guid id, CancellationToken ct)
    {
        var dto = await _mediator.Send(new GetUserByIdQuery(id), ct);
        return dto is null ? NotFound() : Ok(dto);
    }

    /// <summary>
    /// Создаёт нового пользователя.
    /// </summary>
    /// <param name="request">Логин, пароль и роль.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>Созданный пользователь.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UserDto>> Create([FromBody] CreateUserRequest request, CancellationToken ct)
    {
        var dto = await _mediator.Send(
            new CreateUserCommand(request.Username, request.Password, request.Role), ct);
        return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
    }

    /// <summary>
    /// Обновляет логин, пароль и/или роль пользователя.
    /// </summary>
    /// <param name="id">Идентификатор пользователя.</param>
    /// <param name="request">Новые поля (все опциональны).</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>Обновлённый пользователь.</returns>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDto>> Update(
        Guid id, [FromBody] UpdateUserRequest request, CancellationToken ct)
    {
        var dto = await _mediator.Send(
            new UpdateUserCommand(id, request.Username, request.Password, request.Role), ct);
        return Ok(dto);
    }

    /// <summary>
    /// Удаляет пользователя.
    /// </summary>
    /// <param name="id">Идентификатор пользователя.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>204 при успехе.</returns>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new DeleteUserCommand(id), ct);
        return NoContent();
    }
}