using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Catalog.Commands;
using AIBookReader.Application.Catalog.Commands.DeleteBook;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Application.Common.Exceptions;
using AIBookReader.Domain;
using AIBookReader.Domain.Catalog;
using FluentAssertions;
using NSubstitute;
using Xunit;
using TranslationEntity = AIBookReader.Domain.Translation.Translation;

namespace AIBookReader.Tests.Application;

public class DeleteBookCommandHandlerTests
{
    [Fact]
    public async Task Handle_NotFound_Throws()
    {
        var books = Substitute.For<IBookRepository>();
        var translations = Substitute.For<ITranslationRepository>();
        var cache = Substitute.For<ICacheService>();
        var audit = Substitute.For<IAuditLogger>();

        books.GetByIdWithChaptersAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((Book?)null);

        var sut = new DeleteBookCommandHandler(books, translations, cache, audit);

        var act = () => sut.Handle(new DeleteBookCommand(Guid.NewGuid()), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_HappyPath_DeletesTranslationsChaptersCacheAndLogs()
    {
        var books = Substitute.For<IBookRepository>();
        var translations = Substitute.For<ITranslationRepository>();
        var cache = Substitute.For<ICacheService>();
        var audit = Substitute.For<IAuditLogger>();

        var book = Book.Create("B", null, "en", "ru", SourceFormat.Txt, Guid.NewGuid());
        var ch1 = Chapter.Create(book.Id, 1, null, "t");
        var ch2 = Chapter.Create(book.Id, 2, null, "t");
        book.AddChapter(ch1);
        book.AddChapter(ch2);
        book.MarkReady();

        books.GetByIdWithChaptersAsync(book.Id, Arg.Any<CancellationToken>()).Returns(book);

        var t1 = TranslationEntity.Create(ch1.Id, "ru");
        var t2 = TranslationEntity.Create(ch2.Id, "ru");
        translations.GetByChapterIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(new[] { t1, t2 });

        var sut = new DeleteBookCommandHandler(books, translations, cache, audit);

        await sut.Handle(new DeleteBookCommand(book.Id), default);

        await translations.Received(1).DeleteRangeAsync(
            Arg.Is<IEnumerable<Guid>>(ids => ids.Contains(t1.Id) && ids.Contains(t2.Id)),
            Arg.Any<CancellationToken>());
        await books.Received(1).DeleteAsync(book.Id, Arg.Any<CancellationToken>());
        await cache.Received(1).RemoveAsync($"chapter:{ch1.Id}:translation", Arg.Any<CancellationToken>());
        await cache.Received(1).RemoveAsync($"chapter:{ch2.Id}:translation", Arg.Any<CancellationToken>());
        await audit.Received(1).LogAsync(
            "Book", book.Id.ToString(), "book.deleted", Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }
}