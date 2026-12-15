using AIBookReader.Contracts;
using AIBookReader.Contracts.Http.Auth;
using AIBookReader.Contracts.Http.Books;
using AIBookReader.Contracts.Http.Common;
using AIBookReader.Contracts.Http.Translations;
using AIBookReader.Contracts.Http.Users;
using FluentAssertions;
using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Xunit;

namespace AIBookReader.Tests.Integration;

[Collection("Integration")]
public sealed class SmokeTests
{
    private static bool IntegrationEnabled =>
        Environment.GetEnvironmentVariable("RUN_INTEGRATION_TESTS") == "1";

    private readonly IntegrationWebAppFactory _factory;

    public SmokeTests(IntegrationFixture fixture) => _factory = fixture.Factory;

    private async Task<string> LoginAsync(HttpClient client)
    {
        var resp = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Username = "admin", Password = "admin123!" });
        resp.EnsureSuccessStatusCode();
        var body = await resp.Content.ReadFromJsonAsync<LoginResponse>();
        return body!.AccessToken;
    }

    private static HttpClient AuthedClient(HttpClient baseClient, string token)
    {
        baseClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
        return baseClient;
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        if (!IntegrationEnabled) return;

        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/health");

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Login_WithSeedAdmin_ReturnsTokens()
    {
        if (!IntegrationEnabled) return;

        var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Username = "admin", Password = "admin123!" });

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await resp.Content.ReadFromJsonAsync<LoginResponse>();
        body.Should().NotBeNull();
        body!.AccessToken.Should().NotBeNullOrEmpty();
        body.RefreshToken.Should().NotBeNullOrEmpty();
        body.User.Role.Should().Be("Admin");
    }

    [Fact]
    public async Task Books_WithoutToken_ReturnsUnauthorized()
    {
        if (!IntegrationEnabled) return;

        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/api/books");

        resp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Books_WithToken_ReturnsPagedResult()
    {
        if (!IntegrationEnabled) return;

        var client = _factory.CreateClient();
        var token = await LoginAsync(client);
        AuthedClient(client, token);

        var resp = await client.GetAsync("/api/books?page=1&pageSize=10");
        resp.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await resp.Content.ReadFromJsonAsync<PagedResult<BookListItemDto>>();
        body.Should().NotBeNull();
        body!.Page.Should().Be(1);
        body.PageSize.Should().Be(10);
    }
    
    [Fact]
    public async Task Refresh_RotatesTokens()
    {
        if (!IntegrationEnabled) return;

        var client = _factory.CreateClient();
        var loginResp = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest { Username = "admin", Password = "admin123!" });
        var login = await loginResp.Content.ReadFromJsonAsync<LoginResponse>();

        var refreshResp = await client.PostAsJsonAsync("/api/auth/refresh",
            new RefreshRequest { RefreshToken = login!.RefreshToken });

        refreshResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var refreshed = await refreshResp.Content.ReadFromJsonAsync<RefreshResponse>();
        refreshed!.AccessToken.Should().NotBe(login.AccessToken);
        refreshed.RefreshToken.Should().NotBe(login.RefreshToken);
    }
}