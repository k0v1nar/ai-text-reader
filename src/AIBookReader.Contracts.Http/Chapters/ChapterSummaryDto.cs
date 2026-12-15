namespace AIBookReader.Contracts.Http.Chapters;

public sealed record ChapterSummaryDto(
    Guid Id,
    int Number,
    string? Title,
    int CharCount,
    bool NeedsSplitting,
    string Status);