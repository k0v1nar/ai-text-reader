namespace AIBookReader.Contracts;

public sealed record TranslationCompletedMessage(
    Guid ChapterId,
    Guid TranslationId,
    Guid CorrelationId,
    string TranslatedText,
    string ModelName,
    string PromptVersion);