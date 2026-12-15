using AIBookReader.Domain.Audit;
using AIBookReader.Domain.Catalog;
using AIBookReader.Domain.Identity;
using AIBookReader.Domain.Library;
using AIBookReader.Domain.Translation;
using Microsoft.EntityFrameworkCore;

namespace AIBookReader.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<Book> Books { get; }
    DbSet<Chapter> Chapters { get; }
    DbSet<ImportJob> ImportJobs { get; }
    DbSet<AIBookReader.Domain.Translation.Translation> Translations { get; }
    DbSet<TranslationJob> TranslationJobs { get; }
    DbSet<User> Users { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<UserBook> UserBooks { get; }
    DbSet<ReadingProgress> ReadingProgresses { get; }
    DbSet<AuditEvent> AuditEvents { get; }

    Task<int> SaveChangesAsync(CancellationToken ct = default);
}