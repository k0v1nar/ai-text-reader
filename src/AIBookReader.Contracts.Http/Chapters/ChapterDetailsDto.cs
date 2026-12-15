namespace AIBookReader.Contracts.Http.Chapters;

public sealed record ChapterDetailsDto(
    Guid Id,
    Guid BookId,
    int Number,
    string? Title,
    string OriginalText,
    int CharCount,
    bool NeedsSplitting,
    string Status);