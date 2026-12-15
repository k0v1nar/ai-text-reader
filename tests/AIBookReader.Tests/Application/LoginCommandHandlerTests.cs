using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Auth.Commands;
using AIBookReader.Application.Auth.Commands.Login;
using AIBookReader.Domain;
using AIBookReader.Domain.Identity;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace AIBookReader.Tests.Application;

public class LoginCommandHandlerTests
{
    [Fact]
    public async Task Handle_UserNotFound_ThrowsUnauthorized()
    {
        var users = Substitute.For<IUserRepository>();
        var tokens = Substitute.For<IJwtTokenService>();
        var hasher = Substitute.For<IPasswordHasher>();

        users.GetByUsernameAsync("unknown", Arg.Any<CancellationToken>()).Returns((User?)null);

        var sut = new LoginCommandHandler(users, tokens, hasher);

        var act = () => sut.Handle(new LoginCommand("unknown", "pwd"), default);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task Handle_WrongPassword_ThrowsUnauthorized()
    {
        var users = Substitute.For<IUserRepository>();
        var tokens = Substitute.For<IJwtTokenService>();
        var hasher = Substitute.For<IPasswordHasher>();

        var user = User.Create("u", "hash", UserRole.Reader);
        users.GetByUsernameAsync("u", Arg.Any<CancellationToken>()).Returns(user);
        hasher.Verify("pwd", "hash").Returns(false);

        var sut = new LoginCommandHandler(users, tokens, hasher);

        var act = () => sut.Handle(new LoginCommand("u", "pwd"), default);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task Handle_HappyPath_ReturnsTokens_RegistersLogin_SavesRefresh()
    {
        var users = Substitute.For<IUserRepository>();
        var tokens = Substitute.For<IJwtTokenService>();
        var hasher = Substitute.For<IPasswordHasher>();

        var user = User.Create("u", "hash", UserRole.Admin);
        users.GetByUsernameAsync("u", Arg.Any<CancellationToken>()).Returns(user);
        hasher.Verify("pwd", "hash").Returns(true);
        tokens.CreateAccessToken(user.Id, "u", "Admin").Returns("ACCESS");
        tokens.CreateRefreshToken().Returns("REFRESH");

        var sut = new LoginCommandHandler(users, tokens, hasher);

        var resp = await sut.Handle(new LoginCommand("u", "pwd"), default);

        resp.AccessToken.Should().Be("ACCESS");
        resp.RefreshToken.Should().Be("REFRESH");
        resp.User.Username.Should().Be("u");
        resp.User.Role.Should().Be("Admin");
        user.LastLoginAt.Should().NotBeNull();

        await users.Received(1).UpdateAsync(user, Arg.Any<CancellationToken>());
        await users.Received(1).AddRefreshTokenAsync(
            Arg.Is<RefreshToken>(t => t.Token == "REFRESH" && t.IsActive),
            Arg.Any<CancellationToken>());
    }
}