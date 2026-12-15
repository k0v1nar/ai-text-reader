using AIBookReader.Contracts.Http.Users;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Users.Commands.UpdateUser;

public sealed record UpdateUserCommand(
    Guid Id, string? Username, string? Password, string? Role) : IRequest<UserDto>;

