using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Catalog.Queries;
using AIBookReader.Application.Catalog.Queries.GetBooks;
using AIBookReader.Domain;
using AIBookReader.Domain.Catalog;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace AIBookReader.Tests.Application;

public class GetBooksQueryHandlerTests
{
    [Fact]
    public async Task Handle_ReturnsMappedPagedResult()
    {
        var books = Substitute.For<IBookRepository>();
        var items = new[]
        {
            Book.Create("A", "Author A", "en", "ru", SourceFormat.Fb2, Guid.NewGuid()),
            Book.Create("B", null, "en", "ru", SourceFormat.Txt, Guid.NewGuid()),
        };
        books.GetPagedAsync(
            Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<string>(), Arg.Any<bool>(),
            Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns((items, 42));

        var sut = new GetBooksQueryHandler(books);

        var result = await sut.Handle(new GetBooksQuery(), default);

        result.Total.Should().Be(42);
        result.Items.Should().HaveCount(2);
        result.Items[0].Title.Should().Be("A");
        result.Items[0].SourceFormat.Should().Be("Fb2");
    }

    [Fact]
    public async Task Handle_ClampsPageSizeAndPage()
    {
        var books = Substitute.For<IBookRepository>();
        books.GetPagedAsync(
            Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<string>(), Arg.Any<bool>(),
            Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns((Array.Empty<Book>(), 0));

        var sut = new GetBooksQueryHandler(books);

        var result = await sut.Handle(new GetBooksQuery(Page: 0, PageSize: 99999), default);

        result.Page.Should().Be(1);
        result.PageSize.Should().Be(200); // MaxPageSize
        await books.Received(1).GetPagedAsync(
            Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<string>(), Arg.Any<bool>(),
            1, 200, Arg.Any<CancellationToken>());
    }
}