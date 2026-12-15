namespace AIBookReader.Contracts.Http.Chapters;

public sealed class UpdateChapterRequest
{
    public string? Title { get; set; }
    public string OriginalText { get; set; } = string.Empty;
}