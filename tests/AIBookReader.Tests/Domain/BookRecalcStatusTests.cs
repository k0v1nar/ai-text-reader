using AIBookReader.Domain;
using AIBookReader.Domain.Catalog;
using FluentAssertions;
using Xunit;

namespace AIBookReader.Tests.Domain;

public class BookRecalcStatusTests
{
    private static Book NewBook() =>
        Book.Create("Test", null, "zh", "ru", SourceFormat.Fb2, Guid.NewGuid());

    private static Chapter NewChapter(Guid bookId, int number) =>
        Chapter.Create(bookId, number, $"Глава {number}", "текст");

    [Fact]
    public void EmptyBook_RecalcStatus_BecomesDraft()
    {
        var book = NewBook();
        book.RecalcStatus();
        book.Status.Should().Be(BookStatus.Draft);
    }

    [Fact]
    public void ImportedChapters_RecalcStatus_BecomesReady()
    {
        var book = NewBook();
        book.AddChapter(NewChapter(book.Id, 1));
        book.AddChapter(NewChapter(book.Id, 2));

        book.RecalcStatus();

        book.Status.Should().Be(BookStatus.Ready);
    }

    [Fact]
    public void AllTranslated_RecalcStatus_BecomesTranslated()
    {
        var book = NewBook();
        var c1 = NewChapter(book.Id, 1); c1.MarkTranslated();
        var c2 = NewChapter(book.Id, 2); c2.MarkTranslated();
        book.AddChapter(c1);
        book.AddChapter(c2);

        book.RecalcStatus();

        book.Status.Should().Be(BookStatus.Translated);
    }

    [Fact]
    public void PartialTranslated_RecalcStatus_BecomesPartiallyTranslated()
    {
        var book = NewBook();
        var c1 = NewChapter(book.Id, 1); c1.MarkTranslated();
        var c2 = NewChapter(book.Id, 2); // Imported
        book.AddChapter(c1);
        book.AddChapter(c2);

        book.RecalcStatus();

        book.Status.Should().Be(BookStatus.PartiallyTranslated);
    }

    [Fact]
    public void AllFailed_RecalcStatus_BecomesFailed()
    {
        var book = NewBook();
        var c1 = NewChapter(book.Id, 1); c1.MarkFailed();
        book.AddChapter(c1);

        book.RecalcStatus();

        book.Status.Should().Be(BookStatus.Failed);
    }

    [Fact]
    public void TranslatedAndFailed_RecalcStatus_BecomesPartiallyTranslated()
    {
        var book = NewBook();
        var c1 = NewChapter(book.Id, 1); c1.MarkTranslated();
        var c2 = NewChapter(book.Id, 2); c2.MarkFailed();
        book.AddChapter(c1);
        book.AddChapter(c2);

        book.RecalcStatus();

        book.Status.Should().Be(BookStatus.PartiallyTranslated);
    }
}