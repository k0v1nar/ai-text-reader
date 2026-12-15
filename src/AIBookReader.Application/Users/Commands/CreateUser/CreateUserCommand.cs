using AIBookReader.Contracts.Http.Users;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Users.Commands.CreateUser;

public sealed record CreateUserCommand(string Username, string Password, string Role) : IRequest<UserDto>;
