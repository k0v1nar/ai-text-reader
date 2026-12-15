namespace AIBookReader.Contracts.Http.Translations;

public sealed class UpdateTranslationRequest
{
    public string TranslatedText { get; set; } = string.Empty;
}