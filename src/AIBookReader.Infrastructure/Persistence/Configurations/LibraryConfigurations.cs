using AIBookReader.Domain.Library;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AIBookReader.Infrastructure.Persistence.Configurations;

public class UserBookConfiguration : IEntityTypeConfiguration<UserBook>
{
    public void Configure(EntityTypeBuilder<UserBook> b)
    {
        b.ToTable("user_books", "library");
        b.HasKey(x => x.Id);
        b.Property(x => x.SyncToken).IsRequired().HasMaxLength(64);
        b.Property(x => x.DownloadMode).HasConversion<int>();
        b.HasIndex(x => new { x.UserId, x.BookId }).IsUnique();
        b.HasIndex(x => x.UserId);
    }
}

public class ReadingProgressConfiguration : IEntityTypeConfiguration<ReadingProgress>
{
    public void Configure(EntityTypeBuilder<ReadingProgress> b)
    {
        b.ToTable("reading_progress", "library");
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.UserId, x.ChapterId }).IsUnique();
        b.HasIndex(x => x.UserId);
    }
}