using AIBookReader.Domain.Translation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AIBookReader.Infrastructure.Persistence.Configurations;

public class TranslationConfiguration : IEntityTypeConfiguration<Translation>
{
    public void Configure(EntityTypeBuilder<Translation> b)
    {
        b.ToTable("translations", "translation");
        b.HasKey(x => x.Id);
        b.Property(x => x.TargetLanguage).IsRequired().HasMaxLength(8);
        b.Property(x => x.Status).HasConversion<int>();
        b.Property(x => x.ModelName).HasMaxLength(200);
        b.Property(x => x.PromptVersion).HasMaxLength(50);
        b.Property(x => x.ErrorMessage).HasMaxLength(4000);
        b.Property(x => x.LockedBy).HasMaxLength(200);
        b.HasIndex(x => x.ChapterId).IsUnique();
        b.HasIndex(x => x.Status);
    }
}

public class TranslationJobConfiguration : IEntityTypeConfiguration<TranslationJob>
{
    public void Configure(EntityTypeBuilder<TranslationJob> b)
    {
        b.ToTable("translation_jobs", "translation");
        b.HasKey(x => x.Id);
        b.Property(x => x.State).HasConversion<int>();
        b.HasIndex(x => x.TranslationId);
        b.HasIndex(x => x.CorrelationId);
        b.HasIndex(x => x.State);
    }
}