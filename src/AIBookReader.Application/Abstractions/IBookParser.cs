using AIBookReader.Domain;

namespace AIBookReader.Application.Abstractions;

public interface IBookParser
{
    SourceFormat Format { get; }

    IReadOnlyList<ParsedChapter> Parse(Stream content, string? splitRule = null);
}