using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Audit.Queries;
using AIBookReader.Application.Audit.Queries.GetAuditEvents;
using AIBookReader.Domain.Audit;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace AIBookReader.Tests.Application;

public class GetAuditEventsQueryHandlerTests
{
    [Fact]
    public async Task Handle_ReturnsMappedEvents()
    {
        var repo = Substitute.For<IAuditEventRepository>();
        var e1 = AuditEvent.Log(Guid.NewGuid(), "Book", Guid.NewGuid().ToString(), "book.imported");
        var e2 = AuditEvent.Log(null, "Translation", Guid.NewGuid().ToString(), "translation.completed");

        repo.GetPagedAsync(null, null, null, null, 1, 50, Arg.Any<CancellationToken>())
            .Returns((new[] { e1, e2 }, 2));

        var sut = new GetAuditEventsQueryHandler(repo);
        var result = await sut.Handle(new GetAuditEventsQuery(), default);

        result.Total.Should().Be(2);
        result.Items[0].Action.Should().Be("book.imported");
        result.Items[1].Action.Should().Be("translation.completed");
    }
}