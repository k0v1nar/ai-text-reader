using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AIBookReader.Tests.Integration;

public sealed class IntegrationWebAppFactory : WebApplicationFactory<Program>
{
    private readonly IntegrationFixture _fixture;

    public IntegrationWebAppFactory(IntegrationFixture fixture) => _fixture = fixture;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
    }
}