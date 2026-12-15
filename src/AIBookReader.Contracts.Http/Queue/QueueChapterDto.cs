namespace AIBookReader.Contracts.Http.Queue;

public sealed record QueueChapterDto(
    Guid ChapterId,
    int Number,
    string? Title,
    string ChapterStatus,
    Guid? TranslationId,
    string? TranslationStatus,
    int? AttemptCount,
    string? ErrorMessage,
    DateTime? StartedAt,
    DateTime? CompletedAt);