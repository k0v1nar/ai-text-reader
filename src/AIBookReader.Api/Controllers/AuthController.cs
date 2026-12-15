using AIBookReader.Application.Auth.Commands.Login;
using AIBookReader.Application.Auth.Commands.Refresh;
using AIBookReader.Contracts.Http.Auth;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace AIBookReader.Api.Controllers;

/// <summary>
/// Аутентификация: вход по логину/паролю и обновление access-токена.
/// </summary>
[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuthController(IMediator mediator) => _mediator = mediator;

    /// <summary>
    /// Аутентифицирует пользователя и выдаёт пару access/refresh токенов.
    /// </summary>
    /// <param name="request">Логин и пароль.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>Access-токен (JWT, 60 мин), refresh-токен и данные пользователя.</returns>
    /// <response code="200">Успешный вход.</response>
    /// <response code="401">Неверный логин или пароль.</response>
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request, CancellationToken ct)
    {
        var resp = await _mediator.Send(new LoginCommand(request.Username, request.Password), ct);
        return Ok(resp);
    }

    /// <summary>
    /// Обновляет access-токен по действующему refresh-токену.
    /// </summary>
    /// <param name="request">Refresh-токен.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>Новая пара access/refresh токенов.</returns>
    /// <response code="200">Токены обновлены.</response>
    /// <response code="401">Refresh-токен недействителен или истёк.</response>
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(RefreshResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<RefreshResponse>> Refresh(
        [FromBody] RefreshRequest request, CancellationToken ct)
    {
        var resp = await _mediator.Send(new RefreshCommand(request.RefreshToken), ct);
        return Ok(resp);
    }
}