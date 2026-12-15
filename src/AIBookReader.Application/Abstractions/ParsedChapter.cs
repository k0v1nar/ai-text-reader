namespace AIBookReader.Application.Abstractions;

public sealed record ParsedChapter(
    int Number,
    string? Title,
    string Text);