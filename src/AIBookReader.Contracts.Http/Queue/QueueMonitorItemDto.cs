namespace AIBookReader.Contracts.Http.Queue;

public sealed record QueueMonitorItemDto(
    Guid Id,
    Guid BookId,
    int Number,
    string? Title,
    string Status,
    int CharCount,
    DateTime UpdatedAt);