using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Contracts.Http.Auth;
using AIBookReader.Domain.Identity;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Auth.Commands.Refresh;

public sealed class RefreshCommandHandler : IRequestHandler<RefreshCommand, RefreshResponse>
{
    private const int RefreshTokenLifetimeDays = 7;

    private readonly IUserRepository _users;
    private readonly IJwtTokenService _tokens;

    public RefreshCommandHandler(IUserRepository users, IJwtTokenService tokens)
    {
        _users = users;
        _tokens = tokens;
    }

    public async Task<RefreshResponse> Handle(RefreshCommand request, CancellationToken ct)
    {
        var existing = await _users.GetRefreshTokenAsync(request.RefreshToken, ct);
        if (existing is null || !existing.IsActive)
            throw new UnauthorizedAccessException("Invalid or expired refresh token.");

        var user = await _users.GetByIdAsync(existing.UserId, ct)
            ?? throw new UnauthorizedAccessException("User not found.");

        existing.Revoke();
        await _users.UpdateRefreshTokenAsync(existing, ct);

        var newAccess = _tokens.CreateAccessToken(user.Id, user.Username, user.Role.ToString());
        var newRefresh = _tokens.CreateRefreshToken();
        await _users.AddRefreshTokenAsync(
            RefreshToken.Issue(user.Id, newRefresh, TimeSpan.FromDays(RefreshTokenLifetimeDays)), ct);

        return new RefreshResponse(newAccess, newRefresh);
    }
}