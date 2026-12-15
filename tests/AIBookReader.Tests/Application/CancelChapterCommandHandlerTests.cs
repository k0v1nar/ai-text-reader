using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Application.Common.Exceptions;
using AIBookReader.Application.Translation.Commands;
using AIBookReader.Application.Translation.Commands.CancelChapter;
using AIBookReader.Domain;
using AIBookReader.Domain.Catalog;
using FluentAssertions;
using NSubstitute;
using Xunit;
using TranslationEntity = AIBookReader.Domain.Translation.Translation;

namespace AIBookReader.Tests.Application;

public class CancelChapterCommandHandlerTests
{
    [Fact]
    public async Task Handle_NotFound_Throws()
    {
        var chapters = Substitute.For<IChapterRepository>();
        chapters.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((Chapter?)null);

        var sut = new CancelChapterCommandHandler(
            chapters, Substitute.For<ITranslationRepository>(),
            Substitute.For<IBookRepository>(),
            Substitute.For<ICacheService>(),
            Substitute.For<IAuditLogger>());

        var act = () => sut.Handle(new CancelChapterCommand(Guid.NewGuid()), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_NoTranslation_MarksChapterCanceled()
    {
        var chapters = Substitute.For<IChapterRepository>();
        var translations = Substitute.For<ITranslationRepository>();
        var books = Substitute.For<IBookRepository>();
        var cache = Substitute.For<ICacheService>();
        var audit = Substitute.For<IAuditLogger>();

        var book = Book.Create("B", null, "en", "ru", SourceFormat.Txt, Guid.NewGuid());
        var ch = Chapter.Create(book.Id, 1, null, "t");
        ch.MarkQueued();
        book.AddChapter(ch);
        book.MarkReady();

        chapters.GetByIdAsync(ch.Id, Arg.Any<CancellationToken>()).Returns(ch);
        translations.GetByChapterIdAsync(ch.Id, Arg.Any<CancellationToken>())
            .Returns((TranslationEntity?)null);
        books.GetByIdWithChaptersAsync(book.Id, Arg.Any<CancellationToken>()).Returns(book);

        var sut = new CancelChapterCommandHandler(chapters, translations, books, cache, audit);

        await sut.Handle(new CancelChapterCommand(ch.Id), default);

        ch.Status.Should().Be(ChapterStatus.Canceled);
        await chapters.Received(1).UpdateAsync(ch, Arg.Any<CancellationToken>());
        await books.Received(1).UpdateAsync(book, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ExistingTranslation_CancelsBoth()
    {
        var chapters = Substitute.For<IChapterRepository>();
        var translations = Substitute.For<ITranslationRepository>();
        var books = Substitute.For<IBookRepository>();
        var cache = Substitute.For<ICacheService>();
        var audit = Substitute.For<IAuditLogger>();

        var book = Book.Create("B", null, "en", "ru", SourceFormat.Txt, Guid.NewGuid());
        var ch = Chapter.Create(book.Id, 1, null, "t");
        ch.MarkQueued();
        book.AddChapter(ch);
        book.MarkReady();

        var tr = TranslationEntity.Create(ch.Id, "ru");
        tr.MarkQueued();

        chapters.GetByIdAsync(ch.Id, Arg.Any<CancellationToken>()).Returns(ch);
        translations.GetByChapterIdAsync(ch.Id, Arg.Any<CancellationToken>()).Returns(tr);
        books.GetByIdWithChaptersAsync(book.Id, Arg.Any<CancellationToken>()).Returns(book);

        var sut = new CancelChapterCommandHandler(chapters, translations, books, cache, audit);

        await sut.Handle(new CancelChapterCommand(ch.Id), default);

        tr.Status.Should().Be(TranslationStatus.Canceled);
        ch.Status.Should().Be(ChapterStatus.Canceled);
    }
}