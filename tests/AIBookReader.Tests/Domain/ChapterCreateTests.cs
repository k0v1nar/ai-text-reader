using AIBookReader.Domain.Catalog;
using FluentAssertions;
using Xunit;

namespace AIBookReader.Tests.Domain;

public class ChapterCreateTests
{
    [Fact]
    public void Create_SetsCharCountToTextLength()
    {
        var text = new string('字', 5000);
        var ch = Chapter.Create(Guid.NewGuid(), 1, "Глава 1", text);

        ch.CharCount.Should().Be(5000);
        ch.NeedsSplitting.Should().BeFalse();
    }

    [Fact]
    public void Create_TextOver10000_MarksNeedsSplitting()
    {
        var text = new string('字', 10_001);
        var ch = Chapter.Create(Guid.NewGuid(), 1, null, text);

        ch.CharCount.Should().Be(10_001);
        ch.NeedsSplitting.Should().BeTrue();
    }

    [Fact]
    public void Create_TextExactly10000_DoesNotNeedSplitting()
    {
        var text = new string('字', 10_000);
        var ch = Chapter.Create(Guid.NewGuid(), 1, null, text);

        ch.NeedsSplitting.Should().BeFalse();
    }

    [Fact]
    public void Create_EmptyText_CharCountZero()
    {
        var ch = Chapter.Create(Guid.NewGuid(), 1, null, "");
        ch.CharCount.Should().Be(0);
        ch.NeedsSplitting.Should().BeFalse();
    }
}