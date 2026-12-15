using AIBookReader.Domain.Common;

namespace AIBookReader.Domain.Catalog;

public class Book : AggregateRoot<Guid>
{
    public string Title { get; private set; } = default!;
    public string? Author { get; private set; }
    public string OriginalLanguage { get; private set; } = "zh";
    public string TargetLanguage { get; private set; } = "ru";
    public SourceFormat SourceFormat { get; private set; }
    public BookStatus Status { get; private set; } = BookStatus.Draft;
    public int TotalChapters { get; private set; }
    public Guid UploadedByUserId { get; private set; }

    private readonly List<Chapter> _chapters = new();
    public IReadOnlyCollection<Chapter> Chapters => _chapters.AsReadOnly();

    private Book() { }

    public static Book Create(
        string title,
        string? author,
        string originalLanguage,
        string targetLanguage,
        SourceFormat sourceFormat,
        Guid uploadedByUserId)
    {
        return new Book
        {
            Id = Guid.NewGuid(),
            Title = title,
            Author = author,
            OriginalLanguage = originalLanguage,
            TargetLanguage = targetLanguage,
            SourceFormat = sourceFormat,
            UploadedByUserId = uploadedByUserId,
            Status = BookStatus.Draft
        };
    }

    public void AddChapter(Chapter chapter)
    {
        if (chapter.BookId != Id)
            throw new InvalidOperationException("Chapter belongs to another book.");
        _chapters.Add(chapter);
    }

    public void Update(string title, string? author, string originalLanguage, string targetLanguage)
    {
        Title = title;
        Author = author;
        OriginalLanguage = originalLanguage;
        TargetLanguage = targetLanguage;
        Touch();
    }


    public void MarkReady()
    {
        TotalChapters = _chapters.Count;
        Status = BookStatus.Ready;
        Touch();
    }

    public void StartTranslation()
    {
        Status = BookStatus.Translating;
        Touch();
    }

    public void RecalcStatus()
    {
        TotalChapters = _chapters.Count;

        if (_chapters.Count == 0)
        {
            Status = BookStatus.Draft;
            Touch();
            return;
        }

        var translated = _chapters.Count(c => c.Status == ChapterStatus.Translated);
        var failed = _chapters.Count(c => c.Status == ChapterStatus.Failed);

        Status = translated == _chapters.Count
            ? BookStatus.Translated
            : translated == 0 && failed == 0
                ? BookStatus.Ready
                : failed > 0 && translated == 0
                    ? BookStatus.Failed
                    : BookStatus.PartiallyTranslated;

        Touch();
    }
}