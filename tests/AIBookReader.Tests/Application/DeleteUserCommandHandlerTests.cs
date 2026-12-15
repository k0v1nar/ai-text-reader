using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Application.Common.Exceptions;
using AIBookReader.Application.Users.Commands;
using AIBookReader.Application.Users.Commands.DeleteUser;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace AIBookReader.Tests.Application;

public class DeleteUserCommandHandlerTests
{
    [Fact]
    public async Task Handle_CannotDeleteSelf()
    {
        var users = Substitute.For<IUserRepository>();
        var currentUser = Substitute.For<ICurrentUser>();
        var audit = Substitute.For<IAuditLogger>();

        var id = Guid.NewGuid();
        currentUser.UserId.Returns(id);

        var sut = new DeleteUserCommandHandler(users, currentUser, audit);

        var act = () => sut.Handle(new DeleteUserCommand(id), default);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*yourself*");
    }

    [Fact]
    public async Task Handle_NotFound_Throws()
    {
        var users = Substitute.For<IUserRepository>();
        var currentUser = Substitute.For<ICurrentUser>();
        var audit = Substitute.For<IAuditLogger>();

        currentUser.UserId.Returns(Guid.NewGuid());
        users.DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(false);

        var sut = new DeleteUserCommandHandler(users, currentUser, audit);

        var act = () => sut.Handle(new DeleteUserCommand(Guid.NewGuid()), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_HappyPath_DeletesAndAudits()
    {
        var users = Substitute.For<IUserRepository>();
        var currentUser = Substitute.For<ICurrentUser>();
        var audit = Substitute.For<IAuditLogger>();

        var targetId = Guid.NewGuid();
        currentUser.UserId.Returns(Guid.NewGuid());
        users.DeleteAsync(targetId, Arg.Any<CancellationToken>()).Returns(true);

        var sut = new DeleteUserCommandHandler(users, currentUser, audit);

        await sut.Handle(new DeleteUserCommand(targetId), default);

        await audit.Received(1).LogAsync(
            "User", targetId.ToString(), "user.deleted", null, Arg.Any<CancellationToken>());
    }
}