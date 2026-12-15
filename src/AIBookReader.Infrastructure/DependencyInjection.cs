using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Infrastructure.Audit;
using AIBookReader.Infrastructure.Caching;
using AIBookReader.Infrastructure.Messaging;
using AIBookReader.Infrastructure.Parsing;
using AIBookReader.Infrastructure.Persistence;
using AIBookReader.Infrastructure.Persistence.Repositories;
using AIBookReader.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace AIBookReader.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var conn = configuration.GetConnectionString("Default")
                   ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");

        services.AddDbContext<AppDbContext>(o => o.UseNpgsql(conn));
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<ITranslationQueue, RabbitTranslationQueue>();

        services.AddScoped<IBookRepository, BookRepository>();
        services.AddScoped<IChapterRepository, ChapterRepository>();
        services.AddScoped<ITranslationRepository, TranslationRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IAuditEventRepository, AuditEventRepository>(); 
        services.AddScoped<IPasswordHasher, BcryptPasswordHasher>();
        services.AddScoped<ITranslationJobRepository, TranslationJobRepository>(); 
        services.AddScoped<IImportJobRepository, ImportJobRepository>();

        services.AddScoped<IAuditLogger, AuditLogger>();

        // Parsers
        services.AddSingleton<IBookParser, TxtBookParser>();
        services.AddScoped<IBookParser, Fb2BookParser>();

        // JWT
        services.AddScoped<IJwtTokenService, JwtTokenService>();

        // Redis: connection + cache + lock
        var redisConn = configuration["Redis:ConnectionString"]
                        ?? throw new InvalidOperationException("Redis:ConnectionString is not configured.");

        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConn));
        services.AddStackExchangeRedisCache(o => o.Configuration = redisConn);
        services.AddScoped<ICacheService, RedisCacheService>();
        services.AddScoped<IDistributedLock, RedisDistributedLock>();

        return services;
    }
}