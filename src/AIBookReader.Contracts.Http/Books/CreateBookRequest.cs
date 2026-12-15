namespace AIBookReader.Contracts.Http.Books;

public sealed class CreateBookRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Author { get; set; }
    public string OriginalLanguage { get; set; } = "zh";
    public string TargetLanguage { get; set; } = "ru";
    public string SourceFormat { get; set; } = "Fb2";
    public string? SplitRule { get; set; }
}