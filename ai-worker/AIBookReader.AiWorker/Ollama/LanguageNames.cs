namespace AIBookReader.AiWorker.Ollama;

public static class LanguageNames
{
    private static readonly Dictionary<string, string> Map = new(StringComparer.OrdinalIgnoreCase)
    {
        ["zh"] = "Chinese", ["en"] = "English", ["ru"] = "Russian", ["uk"] = "Ukrainian",
        ["de"] = "German", ["fr"] = "French", ["es"] = "Spanish", ["it"] = "Italian",
        ["pt"] = "Portuguese", ["ja"] = "Japanese", ["ko"] = "Korean", ["tr"] = "Turkish",
        ["ar"] = "Arabic", ["pl"] = "Polish", ["cs"] = "Czech", ["nl"] = "Dutch",
        ["vi"] = "Vietnamese", ["th"] = "Thai", ["id"] = "Indonesian", ["ms"] = "Malay",
        ["hi"] = "Hindi", ["fa"] = "Persian", ["he"] = "Hebrew", ["kk"] = "Kazakh",
        ["hy"] = "Armenian", ["ka"] = "Georgian", ["be"] = "Belarusian"
    };

    /// "ru", "ru-RU" -> "Russian"; если пришло уже название — возвращает как есть.
    public static string ToEnglishName(string langOrCode)
    {
        if (string.IsNullOrWhiteSpace(langOrCode)) return langOrCode;
        var code = langOrCode.Trim().Split('-', '_')[0];
        return Map.TryGetValue(code, out var name) ? name : langOrCode.Trim();
    }
}