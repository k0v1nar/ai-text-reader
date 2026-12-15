namespace AIBookReader.Contracts.Http.Translations;

public sealed record TranslationDto(
    Guid Id,
    Guid ChapterId,
    string TargetLanguage,
    string Status,
    string? TranslatedText,
    string? ModelName,
    string? PromptVersion,
    int AttemptCount,
    string? ErrorMessage,
    DateTime? StartedAt,
    DateTime? CompletedAt);