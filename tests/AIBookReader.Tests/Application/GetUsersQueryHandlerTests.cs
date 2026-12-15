using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Users.Queries;
using AIBookReader.Application.Users.Queries.GetUsers;
using AIBookReader.Domain;
using AIBookReader.Domain.Identity;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace AIBookReader.Tests.Application;

public class GetUsersQueryHandlerTests
{
    [Fact]
    public async Task Handle_ReturnsMappedUsers()
    {
        var users = Substitute.For<IUserRepository>();
        var u1 = User.Create("alice", "h", UserRole.Admin);
        var u2 = User.Create("bob", "h", UserRole.Reader);

        users.GetPagedAsync(null, null, 1, 20, Arg.Any<CancellationToken>())
            .Returns((new[] { u1, u2 }, 2));

        var sut = new GetUsersQueryHandler(users);
        var result = await sut.Handle(new GetUsersQuery(), default);

        result.Total.Should().Be(2);
        result.Items[0].Role.Should().Be("Admin");
        result.Items[1].Role.Should().Be("Reader");
    }
}