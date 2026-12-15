using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Contracts.Http.Users;
using AIBookReader.Domain;
using AIBookReader.Domain.Identity;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Users.Commands.CreateUser;

public sealed class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, UserDto>
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _hasher;
    private readonly IAuditLogger _audit;

    public CreateUserCommandHandler(IUserRepository users, IPasswordHasher hasher, IAuditLogger audit)
    {
        _users = users;
        _hasher = hasher;
        _audit = audit;
    }

    public async Task<UserDto> Handle(CreateUserCommand request, CancellationToken ct)
    {
        if (!Enum.TryParse<UserRole>(request.Role, ignoreCase: true, out var role))
            throw new InvalidOperationException($"Invalid role: {request.Role}");

        if (await _users.GetByUsernameAsync(request.Username, ct) is not null)
            throw new InvalidOperationException($"Username '{request.Username}' already exists.");

        var user = User.Create(request.Username, _hasher.Hash(request.Password), role);
        await _users.AddAsync(user, ct);

        await _audit.LogAsync("User", user.Id.ToString(), "user.created", ct: ct);
        return new UserDto(user.Id, user.Username, user.Role.ToString());
    }
}