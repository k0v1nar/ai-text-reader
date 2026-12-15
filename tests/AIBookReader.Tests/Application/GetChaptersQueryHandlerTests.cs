using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Catalog.Queries;
using AIBookReader.Application.Catalog.Queries.GetChapters;
using AIBookReader.Domain.Catalog;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace AIBookReader.Tests.Application;

public class GetChaptersQueryHandlerTests
{
    [Fact]
    public async Task Handle_ReturnsMappedChapters()
    {
        var chapters = Substitute.For<IChapterRepository>();
        var bookId = Guid.NewGuid();
        var ch1 = Chapter.Create(bookId, 1, "One", "t");
        var ch2 = Chapter.Create(bookId, 2, "Two", "t");
        ch2.MarkTranslated();

        chapters.GetPagedByBookAsync(
            bookId, null, null, 1, 50, Arg.Any<CancellationToken>())
            .Returns((new[] { ch1, ch2 }, 2));

        var sut = new GetChaptersQueryHandler(chapters);
        var result = await sut.Handle(new GetChaptersQuery(bookId), default);

        result.Total.Should().Be(2);
        result.Items[0].Title.Should().Be("One");
        result.Items[1].Status.Should().Be("Translated");
    }
}