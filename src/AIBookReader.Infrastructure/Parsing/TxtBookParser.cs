using System.Text;
using System.Text.RegularExpressions;
using AIBookReader.Application.Abstractions;
using AIBookReader.Domain;

namespace AIBookReader.Infrastructure.Parsing;

public sealed class TxtBookParser : IBookParser
{
    public SourceFormat Format => SourceFormat.Txt;

    public IReadOnlyList<ParsedChapter> Parse(Stream content, string? splitRule = null)
    {
        using var reader = new StreamReader(content, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var raw = reader.ReadToEnd().Replace("\r\n", "\n").Replace("\r", "\n").Trim();
        if (string.IsNullOrEmpty(raw)) return Array.Empty<ParsedChapter>();

        var pattern = splitRule
            ?? @"(?m)^(?<title>Глава\s+\d+.*|Chapter\s+\d+.*|第[零一二三四五六七八九十百千0-9]+章.*)$";

        var regex = new Regex(pattern, RegexOptions.Multiline);
        var matches = regex.Matches(raw);

        if (matches.Count == 0)
            return new[] { new ParsedChapter(1, "Глава 1", raw) };

        var chapters = new List<ParsedChapter>();
        for (int i = 0; i < matches.Count; i++)
        {
            var start = matches[i].Index + matches[i].Length;
            var end = i + 1 < matches.Count ? matches[i + 1].Index : raw.Length;
            var text = raw[start..end].Trim();
            if (string.IsNullOrWhiteSpace(text)) continue;
            chapters.Add(new ParsedChapter(i + 1, matches[i].Value.Trim(), text));
        }
        return chapters;
    }
}