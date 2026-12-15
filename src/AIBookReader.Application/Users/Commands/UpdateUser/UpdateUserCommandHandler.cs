using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Application.Common.Exceptions;
using AIBookReader.Contracts.Http.Users;
using AIBookReader.Domain;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Users.Commands.UpdateUser;

public sealed class UpdateUserCommandHandler : IRequestHandler<UpdateUserCommand, UserDto>
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _hasher;
    private readonly IAuditLogger _audit;

    public UpdateUserCommandHandler(IUserRepository users, IPasswordHasher hasher, IAuditLogger audit)
    {
        _users = users;
        _hasher = hasher;
        _audit = audit;
    }

    public async Task<UserDto> Handle(UpdateUserCommand request, CancellationToken ct)
    {
        var user = await _users.GetByIdAsync(request.Id, ct)
            ?? throw new NotFoundException($"User {request.Id} not found.");

        if (!string.IsNullOrWhiteSpace(request.Username) && request.Username != user.Username)
        {
            var existing = await _users.GetByUsernameAsync(request.Username, ct);
            if (existing is not null && existing.Id != user.Id)
                throw new InvalidOperationException($"Username '{request.Username}' already exists.");
            user.ChangeUsername(request.Username);
        }

        if (!string.IsNullOrWhiteSpace(request.Password))
            user.ChangePassword(_hasher.Hash(request.Password));

        if (!string.IsNullOrWhiteSpace(request.Role))
        {
            if (!Enum.TryParse<UserRole>(request.Role, ignoreCase: true, out var role))
                throw new InvalidOperationException($"Invalid role: {request.Role}");
            user.ChangeRole(role);
        }

        await _users.UpdateAsync(user, ct);
        await _audit.LogAsync("User", user.Id.ToString(), "user.updated", ct: ct);
        return new UserDto(user.Id, user.Username, user.Role.ToString());
    }
}
