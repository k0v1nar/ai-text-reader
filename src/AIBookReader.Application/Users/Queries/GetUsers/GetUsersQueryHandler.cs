using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Contracts.Http.Common;
using AIBookReader.Contracts.Http.Users;
using AIBookReader.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Users.Queries.GetUsers;

public sealed class GetUsersQueryHandler : IRequestHandler<GetUsersQuery, PagedResult<UserDto>>
{
    private const int MaxPageSize = 200;
    private readonly IUserRepository _users;

    public GetUsersQueryHandler(IUserRepository users) => _users = users;

    public async Task<PagedResult<UserDto>> Handle(GetUsersQuery request, CancellationToken ct)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = request.PageSize <= 0 ? 20 : Math.Min(MaxPageSize, request.PageSize);

        var (items, total) = await _users.GetPagedAsync(
            request.Search, request.Role, page, pageSize, ct);

        var dtos = items.Select(u => new UserDto(u.Id, u.Username, u.Role.ToString())).ToList();

        return new PagedResult<UserDto>(dtos, total, page, pageSize);
    }
}