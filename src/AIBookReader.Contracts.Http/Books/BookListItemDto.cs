namespace AIBookReader.Contracts.Http.Books;

public sealed record BookListItemDto(
    Guid Id,
    string Title,
    string? Author,
    string OriginalLanguage,
    string TargetLanguage,
    string SourceFormat,
    string Status,
    int TotalChapters,
    DateTime CreatedAt);