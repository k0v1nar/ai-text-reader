using AIBookReader.Contracts.Http.Chapters;

namespace AIBookReader.Contracts.Http.Books;

public sealed record BookDetailsDto(
    Guid Id,
    string Title,
    string? Author,
    string OriginalLanguage,
    string TargetLanguage,
    string SourceFormat,
    string Status,
    int TotalChapters,
    IReadOnlyList<ChapterSummaryDto> Chapters);