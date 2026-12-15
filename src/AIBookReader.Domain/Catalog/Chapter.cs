using AIBookReader.Domain.Common;

namespace AIBookReader.Domain.Catalog;

public class Chapter : Entity<Guid>
{
    public Guid BookId { get; private set; }
    public int Number { get; private set; }
    public string? Title { get; private set; }
    public string OriginalText { get; private set; } = default!;
    public int CharCount { get; private set; }
    public bool NeedsSplitting { get; private set; }
    public ChapterStatus Status { get; private set; } = ChapterStatus.Imported;

    private Chapter() { }

    public static Chapter Create(Guid bookId, int number, string? title, string originalText)
    {
        var len = originalText?.Length ?? 0;
        return new Chapter
        {
            Id = Guid.NewGuid(),
            BookId = bookId,
            Number = number,
            Title = title,
            OriginalText = originalText ?? string.Empty,
            CharCount = len,
            NeedsSplitting = len > 2_000,
            Status = ChapterStatus.Imported
        };
    }

    public void Update(string? title, string originalText)
    {
        Title = title;
        OriginalText = originalText ?? string.Empty;
        CharCount = OriginalText.Length;
        NeedsSplitting = CharCount > 2_000;
        Touch();
    }

    public void ResetToImported()
    {
        Status = ChapterStatus.Imported;
        Touch();
    }

    public void MarkQueued() { Status = ChapterStatus.Queued; Touch(); }
    public void MarkProcessing() { Status = ChapterStatus.Processing; Touch(); }
    public void MarkTranslated() { Status = ChapterStatus.Translated; Touch(); }
    public void MarkFailed() { Status = ChapterStatus.Failed; Touch(); }
    public void MarkCanceled() { Status = ChapterStatus.Canceled; Touch(); }
}