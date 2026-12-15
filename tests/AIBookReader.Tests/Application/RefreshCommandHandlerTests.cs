using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Auth.Commands;
using AIBookReader.Application.Auth.Commands.Refresh;
using AIBookReader.Domain;
using AIBookReader.Domain.Identity;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace AIBookReader.Tests.Application;

public class RefreshCommandHandlerTests
{
    [Fact]
    public async Task Handle_TokenNotFound_ThrowsUnauthorized()
    {
        var users = Substitute.For<IUserRepository>();
        var tokens = Substitute.For<IJwtTokenService>();
        users.GetRefreshTokenAsync("x", Arg.Any<CancellationToken>()).Returns((RefreshToken?)null);

        var sut = new RefreshCommandHandler(users, tokens);

        var act = () => sut.Handle(new RefreshCommand("x"), default);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task Handle_ExpiredToken_ThrowsUnauthorized()
    {
        var users = Substitute.For<IUserRepository>();
        var tokens = Substitute.For<IJwtTokenService>();

        var rt = RefreshToken.Issue(Guid.NewGuid(), "x", TimeSpan.FromSeconds(-1));
        users.GetRefreshTokenAsync("x", Arg.Any<CancellationToken>()).Returns(rt);

        var sut = new RefreshCommandHandler(users, tokens);

        var act = () => sut.Handle(new RefreshCommand("x"), default);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task Handle_RevokedToken_ThrowsUnauthorized()
    {
        var users = Substitute.For<IUserRepository>();
        var tokens = Substitute.For<IJwtTokenService>();

        var rt = RefreshToken.Issue(Guid.NewGuid(), "x", TimeSpan.FromDays(1));
        rt.Revoke();
        users.GetRefreshTokenAsync("x", Arg.Any<CancellationToken>()).Returns(rt);

        var sut = new RefreshCommandHandler(users, tokens);

        var act = () => sut.Handle(new RefreshCommand("x"), default);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task Handle_HappyPath_RotatesTokens_RevokesOld()
    {
        var users = Substitute.For<IUserRepository>();
        var tokens = Substitute.For<IJwtTokenService>();

        var userId = Guid.NewGuid();
        var rt = RefreshToken.Issue(userId, "OLD", TimeSpan.FromDays(7));
        users.GetRefreshTokenAsync("OLD", Arg.Any<CancellationToken>()).Returns(rt);

        var user = User.Create("u", "hash", UserRole.Reader);
        // id пользователя нужно совпасть с rt.UserId — но у нас User.Create генерит свой Id.
        // Заменяем проверку Id: пересоберём rt под user.Id
        rt = RefreshToken.Issue(user.Id, "OLD", TimeSpan.FromDays(7));
        users.GetRefreshTokenAsync("OLD", Arg.Any<CancellationToken>()).Returns(rt);
        users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        tokens.CreateAccessToken(user.Id, "u", "Reader").Returns("NEW_ACCESS");
        tokens.CreateRefreshToken().Returns("NEW_REFRESH");

        var sut = new RefreshCommandHandler(users, tokens);

        var resp = await sut.Handle(new RefreshCommand("OLD"), default);

        resp.AccessToken.Should().Be("NEW_ACCESS");
        resp.RefreshToken.Should().Be("NEW_REFRESH");

        await users.Received(1).UpdateRefreshTokenAsync(
            Arg.Is<RefreshToken>(t => !t.IsActive),
            Arg.Any<CancellationToken>());
        await users.Received(1).AddRefreshTokenAsync(
            Arg.Is<RefreshToken>(t => t.Token == "NEW_REFRESH" && t.IsActive),
            Arg.Any<CancellationToken>());
    }
}