using AIBookReader.Domain;
using AIBookReader.Domain.Catalog;
using FluentAssertions;
using Xunit;

namespace AIBookReader.Tests.Domain;

public class ImportJobTests
{
    [Fact]
    public void Start_SetsRunningWithFormatAndSplitRule()
    {
        var bookId = Guid.NewGuid();
        var job = ImportJob.Start(bookId, SourceFormat.Fb2, "regex");

        job.Status.Should().Be(ImportStatus.Running);
        job.BookId.Should().Be(bookId);
        job.Format.Should().Be(SourceFormat.Fb2);
        job.SplitRule.Should().Be("regex");
        job.Error.Should().BeNull();
    }

    [Fact]
    public void Complete_SetsCompleted()
    {
        var job = ImportJob.Start(Guid.NewGuid(), SourceFormat.Txt);
        job.Complete();
        job.Status.Should().Be(ImportStatus.Completed);
    }

    [Fact]
    public void Fail_SetsFailedWithError()
    {
        var job = ImportJob.Start(Guid.NewGuid(), SourceFormat.Txt);
        job.Fail("parse error");
        job.Status.Should().Be(ImportStatus.Failed);
        job.Error.Should().Be("parse error");
    }
}