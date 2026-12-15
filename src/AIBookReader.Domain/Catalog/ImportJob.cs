using AIBookReader.Domain.Common;

namespace AIBookReader.Domain.Catalog;

public class ImportJob : Entity<Guid>
{
    public Guid BookId { get; private set; }
    public SourceFormat Format { get; private set; }
    public string? SplitRule { get; private set; }
    public ImportStatus Status { get; private set; } = ImportStatus.Running;
    public string? Error { get; private set; }

    private ImportJob() { }

    public static ImportJob Start(Guid bookId, SourceFormat format, string? splitRule = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            BookId = bookId,
            Format = format,
            SplitRule = splitRule,
            Status = ImportStatus.Running
        };

    public void Complete() { Status = ImportStatus.Completed; Touch(); }

    public void Fail(string error)
    {
        Status = ImportStatus.Failed;
        Error = error;
        Touch();
    }
}