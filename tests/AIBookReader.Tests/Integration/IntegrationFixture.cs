using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Testcontainers.Redis;
using Xunit;

namespace AIBookReader.Tests.Integration;

public sealed class IntegrationFixture : IAsyncLifetime
{
    public PostgreSqlContainer Postgres { get; } = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("aibookreader")
        .WithUsername("aibookreader")
        .WithPassword("test_password")
        .WithCleanUp(true)
        .Build();

    public RedisContainer Redis { get; } = new RedisBuilder()
        .WithImage("redis:7-alpine")
        .WithCleanUp(true)
        .Build();

    public RabbitMqContainer RabbitMq { get; } = new RabbitMqBuilder()
        .WithImage("rabbitmq:3-management-alpine")
        .WithCleanUp(true)
        .Build();

    private IntegrationWebAppFactory? _factory;
    public IntegrationWebAppFactory Factory => _factory ??= new IntegrationWebAppFactory(this);

    private static readonly string[] EnvKeys =
    {
        "ConnectionStrings__Default",
        "Redis__ConnectionString",
        "RabbitMQ__Host",
        "RabbitMQ__Port",
        "RabbitMQ__User",
        "RabbitMQ__Pass",
        "Jwt__Key",
        "Jwt__Issuer",
        "Jwt__Audience",
    };

    public async Task InitializeAsync()
    {
        await Task.WhenAll(
            Postgres.StartAsync(),
            Redis.StartAsync(),
            RabbitMq.StartAsync());

        var redisConn = $"{Redis.Hostname}:{Redis.GetMappedPublicPort(6379)}";

        Environment.SetEnvironmentVariable("ConnectionStrings__Default", Postgres.GetConnectionString());
        Environment.SetEnvironmentVariable("Redis__ConnectionString", redisConn);
        Environment.SetEnvironmentVariable("RabbitMQ__Host", RabbitMq.Hostname);
        Environment.SetEnvironmentVariable("RabbitMQ__Port", RabbitMq.GetMappedPublicPort(5672).ToString());
        Environment.SetEnvironmentVariable("RabbitMQ__User", "guest");
        Environment.SetEnvironmentVariable("RabbitMQ__Pass", "guest");
        Environment.SetEnvironmentVariable("Jwt__Key", "integration_test_signing_key_at_least_32_bytes_long_xxxx");
        Environment.SetEnvironmentVariable("Jwt__Issuer", "AIBookReader");
        Environment.SetEnvironmentVariable("Jwt__Audience", "AIBookReader");

        // Триггерим старт хоста — миграция, seed
        _ = Factory.Server;
    }

    public async Task DisposeAsync()
    {
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
            _factory = null;
        }

        foreach (var key in EnvKeys)
            Environment.SetEnvironmentVariable(key, null);

        await Task.WhenAll(
            Postgres.DisposeAsync().AsTask(),
            Redis.DisposeAsync().AsTask(),
            RabbitMq.DisposeAsync().AsTask());
    }
}

[CollectionDefinition("Integration")]
public sealed class IntegrationCollection : ICollectionFixture<IntegrationFixture> { }