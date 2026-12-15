using System.Text.RegularExpressions;

namespace AIBookReader.AiWorker.Ollama;

public static class OutputSanitizer
{
    private static readonly Regex Think =
        new(@"<think>.*?</think>", RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex SpecialToken = new(@"<\|[^|>]*\|>", RegexOptions.Compiled);
    private static readonly Regex LeadingLabel =
        new(@"^\s*(Перевод|Translation|Translated text)\s*:\s*", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex LeadingFence = new(@"^\s*```[a-zA-Z]*\n", RegexOptions.Compiled);
    private static readonly Regex TrailingFence = new(@"\n```\s*$", RegexOptions.Compiled);

    public static string Clean(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;

        var text = raw.Replace("\r\n", "\n");

        text = Think.Replace(text, "");

        // обрезаем по первому спецтокену (<|...|>), а не по любым "<|" / "|>"
        var m = SpecialToken.Match(text);
        if (m.Success) text = text[..m.Index];

        // служебные обёртки убираем только по краям
        text = LeadingFence.Replace(text, "");
        text = TrailingFence.Replace(text, "");
        text = LeadingLabel.Replace(text, "");

        text = Regex.Replace(text, @"[ \t]+\n", "\n");
        text = Regex.Replace(text, @"\n{3,}", "\n\n");
        return text.Trim();
    }
}