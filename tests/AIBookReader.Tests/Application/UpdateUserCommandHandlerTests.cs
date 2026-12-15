using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Application.Common.Exceptions;
using AIBookReader.Application.Users.Commands;
using AIBookReader.Application.Users.Commands.UpdateUser;
using AIBookReader.Domain;
using AIBookReader.Domain.Identity;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace AIBookReader.Tests.Application;

public class UpdateUserCommandHandlerTests
{
    [Fact]
    public async Task Handle_NotFound_Throws()
    {
        var users = Substitute.For<IUserRepository>();
        users.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((User?)null);

        var sut = new UpdateUserCommandHandler(
            users, Substitute.For<IPasswordHasher>(), Substitute.For<IAuditLogger>());

        var act = () => sut.Handle(new UpdateUserCommand(Guid.NewGuid(), "x", null, null), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_HappyPath_ChangesUsernamePasswordRole()
    {
        var users = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher>();
        var audit = Substitute.For<IAuditLogger>();

        var user = User.Create("old", "oldHash", UserRole.Reader);
        users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        users.GetByUsernameAsync("new", Arg.Any<CancellationToken>()).Returns((User?)null);
        hasher.Hash("newPwd").Returns("NEWHASH");

        var sut = new UpdateUserCommandHandler(users, hasher, audit);

        var dto = await sut.Handle(new UpdateUserCommand(user.Id, "new", "newPwd", "Admin"), default);

        user.Username.Should().Be("new");
        user.PasswordHash.Should().Be("NEWHASH");
        user.Role.Should().Be(UserRole.Admin);
        dto.Role.Should().Be("Admin");
        await users.Received(1).UpdateAsync(user, Arg.Any<CancellationToken>());
        await audit.Received(1).LogAsync(
            "User", user.Id.ToString(), "user.updated", null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_DuplicateUsernameOfAnotherUser_Throws()
    {
        var users = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher>();
        var audit = Substitute.For<IAuditLogger>();

        var user = User.Create("u1", "h", UserRole.Reader);
        var other = User.Create("taken", "h", UserRole.Reader);

        users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        users.GetByUsernameAsync("taken", Arg.Any<CancellationToken>()).Returns(other);

        var sut = new UpdateUserCommandHandler(users, hasher, audit);

        var act = () => sut.Handle(new UpdateUserCommand(user.Id, "taken", null, null), default);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already exists*");
    }
}