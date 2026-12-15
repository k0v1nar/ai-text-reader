using System.Text;
using AIBookReader.Application.Abstractions;
using AIBookReader.Domain;
using Fb2.Document;
using Fb2.Document.Constants;
using Fb2.Document.Models;

namespace AIBookReader.Infrastructure.Parsing;

public sealed class Fb2BookParser : IBookParser
{
    public SourceFormat Format => SourceFormat.Fb2;

    public IReadOnlyList<ParsedChapter> Parse(Stream content, string? splitRule = null)
    {
        var doc = new Fb2Document();
        doc.Load(content);

        // Ищем основной <body> (без name="notes" и т.п.)
        var body = doc.Bodies
            .FirstOrDefault(b => string.IsNullOrEmpty(b.GetAttribute(AttributeNames.Name)?.Value))
            ?? doc.Bodies.FirstOrDefault()
            ?? throw new InvalidOperationException("FB2: <body> not found.");

        var topSections = body.GetChildren<BodySection>().ToList();

        // Если секций нет — весь текст body как одна глава
        if (topSections.Count == 0)
        {
            var text = ExtractBodyText(body);
            if (string.IsNullOrWhiteSpace(text)) return Array.Empty<ParsedChapter>();
            return new[] { new ParsedChapter(1, null, text) };
        }

        var chapters = new List<ParsedChapter>();
        var number = 1;

        foreach (var top in topSections)
        {
            var nested = top.GetChildren<BodySection>().ToList();

            if (nested.Count > 0)
            {
                // Если у секции есть вложенные — берём их как отдельные главы
                foreach (var sub in nested)
                {
                    var title = ExtractTitle(sub);
                    var text = ExtractSectionText(sub);
                    if (string.IsNullOrWhiteSpace(text)) continue;
                    chapters.Add(new ParsedChapter(number++, title, text));
                }
            }
            else
            {
                var title = ExtractTitle(top);
                var text = ExtractSectionText(top);
                if (string.IsNullOrWhiteSpace(text)) continue;
                chapters.Add(new ParsedChapter(number++, title, text));
            }
        }

        return chapters;
    }

    private static string? ExtractTitle(BodySection section)
    {
        var title = section.GetFirstChild<Title>()?.ToString().Trim();
        return string.IsNullOrWhiteSpace(title) ? null : title;
    }

    private static string ExtractSectionText(BodySection section)
    {
        var sb = new StringBuilder();

        foreach (var p in section.GetDescendants<Paragraph>())
        {
            var text = p.ToString().Trim();
            if (!string.IsNullOrWhiteSpace(text))
                sb.Append(text).Append("\n\n");
        }

        return sb.ToString().Trim();
    }


    private static string ExtractBodyText(BookBody body)
    {
        var sb = new StringBuilder();

        foreach (var p in body.GetDescendants<Paragraph>())
        {
            var text = p.ToString().Trim();
            if (!string.IsNullOrWhiteSpace(text))
                sb.Append(text).Append("\n\n");
        }

        return sb.ToString().Trim();
    }
}