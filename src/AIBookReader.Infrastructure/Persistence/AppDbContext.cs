using AIBookReader.Application.Abstractions;
using AIBookReader.Domain.Audit;
using AIBookReader.Domain.Catalog;
using AIBookReader.Domain.Identity;
using AIBookReader.Domain.Library;
using AIBookReader.Domain.Translation;
using Microsoft.EntityFrameworkCore;

namespace AIBookReader.Infrastructure.Persistence;

public class AppDbContext : DbContext, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Book> Books => Set<Book>();
    public DbSet<Chapter> Chapters => Set<Chapter>();
    public DbSet<ImportJob> ImportJobs => Set<ImportJob>();
    public DbSet<Translation> Translations => Set<Translation>();
    public DbSet<TranslationJob> TranslationJobs => Set<TranslationJob>();
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<UserBook> UserBooks => Set<UserBook>();
    public DbSet<ReadingProgress> ReadingProgresses => Set<ReadingProgress>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}