using AIBookReader.Contracts.Http.Common;
using AIBookReader.Contracts.Http.Users;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Users.Queries.GetUsers;

public sealed record GetUsersQuery(
    string? Search = null,
    string? Role = null,
    int Page = 1,
    int PageSize = 20) : IRequest<PagedResult<UserDto>>;