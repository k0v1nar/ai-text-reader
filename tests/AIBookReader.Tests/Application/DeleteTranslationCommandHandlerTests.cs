using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Application.Common.Exceptions;
using AIBookReader.Application.Translation.Commands;
using AIBookReader.Application.Translation.Commands.DeleteTranslation;
using AIBookReader.Domain;
using AIBookReader.Domain.Catalog;
using FluentAssertions;
using NSubstitute;
using Xunit;
using TranslationEntity = AIBookReader.Domain.Translation.Translation;

namespace AIBookReader.Tests.Application;

public class DeleteTranslationCommandHandlerTests
{
    [Fact]
    public async Task Handle_NotFound_Throws()
    {
        var translations = Substitute.For<ITranslationRepository>();
        translations.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((TranslationEntity?)null);

        var sut = new DeleteTranslationCommandHandler(
            translations, Substitute.For<IChapterRepository>(),
            Substitute.For<IBookRepository>(), Substitute.For<ICacheService>(),
            Substitute.For<IAuditLogger>());

        var act = () => sut.Handle(new DeleteTranslationCommand(Guid.NewGuid()), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_HappyPath_ResetsChapterAndRecalcBook()
    {
        var translations = Substitute.For<ITranslationRepository>();
        var chapters = Substitute.For<IChapterRepository>();
        var books = Substitute.For<IBookRepository>();
        var cache = Substitute.For<ICacheService>();
        var audit = Substitute.For<IAuditLogger>();

        var book = Book.Create("B", null, "en", "ru", SourceFormat.Txt, Guid.NewGuid());
        var ch = Chapter.Create(book.Id, 1, null, "t");
        ch.MarkTranslated();
        book.AddChapter(ch);
        book.MarkReady();

        var tr = TranslationEntity.Create(ch.Id, "ru");
        tr.MarkProcessing("w");
        tr.Complete("done", "m", "v");

        translations.GetByIdAsync(tr.Id, Arg.Any<CancellationToken>()).Returns(tr);
        chapters.GetByIdAsync(ch.Id, Arg.Any<CancellationToken>()).Returns(ch);
        books.GetByIdWithChaptersAsync(book.Id, Arg.Any<CancellationToken>()).Returns(book);
        translations.DeleteAsync(tr.Id, Arg.Any<CancellationToken>()).Returns(true);

        var sut = new DeleteTranslationCommandHandler(translations, chapters, books, cache, audit);

        await sut.Handle(new DeleteTranslationCommand(tr.Id), default);

        ch.Status.Should().Be(ChapterStatus.Imported);
        await chapters.Received(1).UpdateAsync(ch, Arg.Any<CancellationToken>());
        await books.Received(1).UpdateAsync(book, Arg.Any<CancellationToken>());
        await cache.Received(1).RemoveAsync(
            $"chapter:{ch.Id}:translation", Arg.Any<CancellationToken>());
    }
}