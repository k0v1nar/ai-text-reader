using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Catalog.Commands;
using AIBookReader.Application.Catalog.Commands.UpdateBook;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Application.Common.Exceptions;
using AIBookReader.Domain;
using AIBookReader.Domain.Catalog;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace AIBookReader.Tests.Application;

public class UpdateBookCommandHandlerTests
{
    [Fact]
    public async Task Handle_NotFound_Throws()
    {
        var books = Substitute.For<IBookRepository>();
        var audit = Substitute.For<IAuditLogger>();
        books.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Book?)null);

        var sut = new UpdateBookCommandHandler(books, audit);

        var act = () => sut.Handle(
            new UpdateBookCommand(Guid.NewGuid(), "T", null, "en", "ru"), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_HappyPath_UpdatesAndAudits()
    {
        var books = Substitute.For<IBookRepository>();
        var audit = Substitute.For<IAuditLogger>();

        var book = Book.Create("Old", null, "zh", "ru", SourceFormat.Txt, Guid.NewGuid());
        books.GetByIdAsync(book.Id, Arg.Any<CancellationToken>()).Returns(book);

        var sut = new UpdateBookCommandHandler(books, audit);

        await sut.Handle(new UpdateBookCommand(book.Id, "New Title", "Author", "en", "ru"), default);

        book.Title.Should().Be("New Title");
        book.Author.Should().Be("Author");
        book.OriginalLanguage.Should().Be("en");
        await books.Received(1).UpdateAsync(book, Arg.Any<CancellationToken>());
        await audit.Received(1).LogAsync(
            "Book", book.Id.ToString(), "book.updated", null, Arg.Any<CancellationToken>());
    }
}