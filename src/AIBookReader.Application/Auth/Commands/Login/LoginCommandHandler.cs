using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Contracts.Http.Auth;
using AIBookReader.Contracts.Http.Users;
using AIBookReader.Domain.Identity;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Auth.Commands.Login;

public sealed class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResponse>
{
    private const int RefreshTokenLifetimeDays = 7;

    private readonly IUserRepository _users;
    private readonly IJwtTokenService _tokens;
    private readonly IPasswordHasher _hasher;

    public LoginCommandHandler(IUserRepository users, IJwtTokenService tokens, IPasswordHasher hasher)
    {
        _users = users;
        _tokens = tokens;
        _hasher = hasher;
    }

    public async Task<LoginResponse> Handle(LoginCommand request, CancellationToken ct)
    {
        var user = await _users.GetByUsernameAsync(request.Username, ct);
        if (user is null || !_hasher.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid username or password.");

        user.RegisterLogin();
        await _users.UpdateAsync(user, ct);

        var access = _tokens.CreateAccessToken(user.Id, user.Username, user.Role.ToString());
        var refresh = _tokens.CreateRefreshToken();
        await _users.AddRefreshTokenAsync(
            RefreshToken.Issue(user.Id, refresh, TimeSpan.FromDays(RefreshTokenLifetimeDays)), ct);

        return new LoginResponse(access, refresh, new UserDto(user.Id, user.Username, user.Role.ToString()));
    }
}