using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Application.Users.Commands;
using AIBookReader.Application.Users.Commands.CreateUser;
using AIBookReader.Domain;
using AIBookReader.Domain.Identity;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace AIBookReader.Tests.Application;

public class CreateUserCommandHandlerTests
{
    [Fact]
    public async Task Handle_InvalidRole_Throws()
    {
        var sut = new CreateUserCommandHandler(
            Substitute.For<IUserRepository>(),
            Substitute.For<IPasswordHasher>(),
            Substitute.For<IAuditLogger>());

        var act = () => sut.Handle(new CreateUserCommand("u", "p", "Superman"), default);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Invalid role*");
    }

    [Fact]
    public async Task Handle_DuplicateUsername_Throws()
    {
        var users = Substitute.For<IUserRepository>();
        users.GetByUsernameAsync("u", Arg.Any<CancellationToken>())
            .Returns(User.Create("u", "h", UserRole.Reader));

        var sut = new CreateUserCommandHandler(
            users, Substitute.For<IPasswordHasher>(), Substitute.For<IAuditLogger>());

        var act = () => sut.Handle(new CreateUserCommand("u", "p", "Reader"), default);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already exists*");
    }

    [Fact]
    public async Task Handle_HappyPath_HashesAndSaves()
    {
        var users = Substitute.For<IUserRepository>();
        var hasher = Substitute.For<IPasswordHasher>();
        var audit = Substitute.For<IAuditLogger>();

        users.GetByUsernameAsync("u", Arg.Any<CancellationToken>()).Returns((User?)null);
        hasher.Hash("pwd").Returns("HASHED");

        var sut = new CreateUserCommandHandler(users, hasher, audit);

        var dto = await sut.Handle(new CreateUserCommand("u", "pwd", "Admin"), default);

        dto.Username.Should().Be("u");
        dto.Role.Should().Be("Admin");
        await users.Received(1).AddAsync(
            Arg.Is<User>(u => u.PasswordHash == "HASHED" && u.Role == UserRole.Admin),
            Arg.Any<CancellationToken>());
        await audit.Received(1).LogAsync(
            "User", dto.Id.ToString(), "user.created", null, Arg.Any<CancellationToken>());
    }
}