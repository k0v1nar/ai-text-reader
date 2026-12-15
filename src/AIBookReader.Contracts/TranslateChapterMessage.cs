namespace AIBookReader.Contracts;

public sealed record TranslateChapterMessage(
    Guid ChapterId,
    Guid TranslationId,
    Guid CorrelationId,
    string OriginalText,
    string SourceLanguage,
    string TargetLanguage,
    int CharCount);