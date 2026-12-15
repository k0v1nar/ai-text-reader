namespace AIBookReader.Contracts;

public sealed record TranslationStartedMessage(
    Guid ChapterId,
    Guid TranslationId,
    Guid CorrelationId,
    string WorkerId);