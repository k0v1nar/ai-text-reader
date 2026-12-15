namespace AIBookReader.Contracts;

public sealed record TranslationFailedMessage(
    Guid ChapterId,
    Guid TranslationId,
    Guid CorrelationId,
    string Error,
    int AttemptCount);