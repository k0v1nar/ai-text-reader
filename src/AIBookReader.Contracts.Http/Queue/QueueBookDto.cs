namespace AIBookReader.Contracts.Http.Queue;

public sealed record QueueBookDto(
    Guid BookId,
    string Status,
    int TotalChapters,
    IReadOnlyList<QueueChapterDto> Chapters);