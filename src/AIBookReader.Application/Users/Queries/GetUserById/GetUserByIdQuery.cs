using AIBookReader.Contracts.Http.Users;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Users.Queries.GetUserById;

public sealed record GetUserByIdQuery(Guid Id) : IRequest<UserDto?>;