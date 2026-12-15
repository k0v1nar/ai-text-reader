using AIBookReader.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AIBookReader.Infrastructure.Persistence.Configurations;

public class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> b)
    {
        b.ToTable("books", "catalog");
        b.HasKey(x => x.Id);
        b.Property(x => x.Title).IsRequired().HasMaxLength(500);
        b.Property(x => x.Author).HasMaxLength(300);
        b.Property(x => x.OriginalLanguage).IsRequired().HasMaxLength(8);
        b.Property(x => x.TargetLanguage).IsRequired().HasMaxLength(8);
        b.Property(x => x.SourceFormat).HasConversion<int>();
        b.Property(x => x.Status).HasConversion<int>();
        b.Property(x => x.UploadedByUserId).IsRequired();
        b.HasIndex(x => x.Status);

        b.HasMany(x => x.Chapters)
            .WithOne()
            .HasForeignKey(c => c.BookId)
            .OnDelete(DeleteBehavior.Cascade);

        b.Navigation(x => x.Chapters).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class ChapterConfiguration : IEntityTypeConfiguration<Chapter>
{
    public void Configure(EntityTypeBuilder<Chapter> b)
    {
        b.ToTable("chapters", "catalog");
        b.HasKey(x => x.Id);
        b.Property(x => x.Title).HasMaxLength(500);
        b.Property(x => x.OriginalText).IsRequired();
        b.Property(x => x.Status).HasConversion<int>();
        b.HasIndex(x => new { x.BookId, x.Number }).IsUnique();
        b.HasIndex(x => x.Status);
    }
}

public class ImportJobConfiguration : IEntityTypeConfiguration<ImportJob>
{
    public void Configure(EntityTypeBuilder<ImportJob> b)
    {
        b.ToTable("import_jobs", "catalog");
        b.HasKey(x => x.Id);
        b.Property(x => x.Format).HasConversion<int>();
        b.Property(x => x.Status).HasConversion<int>();
        b.Property(x => x.SplitRule).HasMaxLength(500);
        b.Property(x => x.Error).HasMaxLength(2000);
        b.HasIndex(x => x.BookId);
    }
}