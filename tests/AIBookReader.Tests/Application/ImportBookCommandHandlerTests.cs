using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Catalog.Commands;
using AIBookReader.Application.Catalog.Commands.ImportBook;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Domain;
using AIBookReader.Domain.Catalog;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace AIBookReader.Tests.Application;

public class ImportBookCommandHandlerTests
{
    private static ImportBookCommand NewCommand(SourceFormat format = SourceFormat.Fb2) =>
        new ImportBookCommand(
            Title: "Test",
            Author: null,
            OriginalLanguage: "zh",
            TargetLanguage: "ru",
            SourceFormat: format,
            SplitRule: null,
            Content: Stream.Null,
            UploadedByUserId: Guid.NewGuid());

    private static (
        IBookRepository books,
        IImportJobRepository jobs,
        IAuditLogger audit,
        ImportBookCommandHandler sut) NewSut(IBookParser[] parsers)
    {
        var books = Substitute.For<IBookRepository>();
        var jobs = Substitute.For<IImportJobRepository>();
        var audit = Substitute.For<IAuditLogger>();
        var sut = new ImportBookCommandHandler(books, jobs, parsers, audit);
        return (books, jobs, audit, sut);
    }

    [Fact]
    public async Task Handle_NoParserForFormat_ThrowsInvalidOperation()
    {
        var (_, _, _, sut) = NewSut(Array.Empty<IBookParser>());

        var act = () => sut.Handle(NewCommand(SourceFormat.Fb2), default);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Fb2*");
    }

    [Fact]
    public async Task Handle_ParserThrows_ThrowsWrappedException_AndImportJobFailed()
    {
        var parser = Substitute.For<IBookParser>();
        parser.Format.Returns(SourceFormat.Fb2);
        parser.Parse(Arg.Any<Stream>(), Arg.Any<string?>())
            .Returns(_ => throw new InvalidOperationException("bad xml"));

        var (_, jobs, _, sut) = NewSut(new[] { parser });

        var act = () => sut.Handle(NewCommand(SourceFormat.Fb2), default);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Failed to parse book*");

        await jobs.Received(1).AddAsync(
            Arg.Any<ImportJob>(), Arg.Any<CancellationToken>());

        await jobs.Received(1).UpdateAsync(
            Arg.Is<ImportJob>(j =>
                j.Status == ImportStatus.Failed &&
                j.Error != null &&
                j.Error.Contains("bad xml")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ParserReturnsEmpty_ThrowsNoChapters_AndImportJobFailed()
    {
        var parser = Substitute.For<IBookParser>();
        parser.Format.Returns(SourceFormat.Txt);
        parser.Parse(Arg.Any<Stream>(), Arg.Any<string?>())
            .Returns(Array.Empty<ParsedChapter>());

        var (_, jobs, _, sut) = NewSut(new[] { parser });

        var act = () => sut.Handle(NewCommand(SourceFormat.Txt), default);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*No chapters were parsed*");

        await jobs.Received(1).AddAsync(
            Arg.Any<ImportJob>(), Arg.Any<CancellationToken>());

        await jobs.Received(1).UpdateAsync(
            Arg.Is<ImportJob>(j => j.Status == ImportStatus.Failed),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_HappyPath_AddsBook_CompletesImportJob_LogsAudit()
    {
        var parser = Substitute.For<IBookParser>();
        parser.Format.Returns(SourceFormat.Txt);
        parser.Parse(Arg.Any<Stream>(), Arg.Any<string?>())
            .Returns(new[]
            {
            new ParsedChapter(1, "Глава 1", "text 1"),
            new ParsedChapter(2, "Глава 2", "text 2"),
            });

        var (books, jobs, audit, sut) = NewSut(new[] { parser });

        var bookId = await sut.Handle(NewCommand(SourceFormat.Txt), default);

        bookId.Should().NotBe(Guid.Empty);

        await books.Received(1).AddAsync(
            Arg.Is<Book>(b =>
                b.Id == bookId &&
                b.TotalChapters == 2 &&
                b.Status == BookStatus.Ready),
            Arg.Any<CancellationToken>());

        await jobs.Received(1).AddAsync(
            Arg.Any<ImportJob>(), Arg.Any<CancellationToken>());

        await jobs.Received(1).UpdateAsync(
            Arg.Is<ImportJob>(j =>
                j.Status == ImportStatus.Completed &&
                j.BookId == bookId),
            Arg.Any<CancellationToken>());

        await audit.Received(1).LogAsync(
            "Book", bookId.ToString(), "book.imported",
            Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }
}