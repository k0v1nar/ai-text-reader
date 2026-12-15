using System.Text;
using System.Text.RegularExpressions;
using AIBookReader.AiWorker.Ollama;
using AIBookReader.AiWorker.Redis;
using AIBookReader.Contracts;
using MassTransit;

namespace AIBookReader.AiWorker.Consumers;

public sealed class TranslateChapterConsumer : IConsumer<TranslateChapterMessage>
{
    private static readonly string WorkerId =
        Environment.GetEnvironmentVariable("HOSTNAME")
        ?? $"{Environment.MachineName}:{Environment.ProcessId}";

    private static readonly TimeSpan LockTtl = TimeSpan.FromMinutes(30);

    private const int MaxRetries = 3;          // должно совпадать с UseMessageRetry в Program.cs
    private const int MaxModelAttempts = 3;    // попыток на один чанк

    private readonly OllamaClient _ollama;
    private readonly RedisDistributedLock _lock;
    private readonly IConfiguration _cfg;
    private readonly ILogger<TranslateChapterConsumer> _log;

    public TranslateChapterConsumer(
        OllamaClient ollama,
        RedisDistributedLock @lock,
        IConfiguration cfg,
        ILogger<TranslateChapterConsumer> log)
    {
        _ollama = ollama;
        _lock = @lock;
        _cfg = cfg;
        _log = log;
    }

    private sealed record Chunk(List<string> Paragraphs, bool ContinuesPrevious);

    public async Task Consume(ConsumeContext<TranslateChapterMessage> context)
    {
        var msg = context.Message;
        var ct = context.CancellationToken;
        var lockKey = $"lock:translate:{msg.ChapterId}";

        var acquired = await _lock.TryAcquireAsync(lockKey, WorkerId, LockTtl, ct);
        if (!acquired)
        {
            _log.LogWarning("Lock busy for chapter {ChapterId}, will retry", msg.ChapterId);
            throw new InvalidOperationException($"Lock busy for chapter {msg.ChapterId}");
        }

        try
        {
            await context.Publish(new TranslationStartedMessage(
                msg.ChapterId, msg.TranslationId, msg.CorrelationId, WorkerId));

            var maxChars = _cfg.GetValue("AiWorker:ChunkSizeChars", 2000);
            var srcLang = LanguageNames.ToEnglishName(msg.SourceLanguage);
            var tgtLang = LanguageNames.ToEnglishName(msg.TargetLanguage);

            var (paragraphs, separator) = ParseParagraphs(msg.OriginalText);
            var chunks = BuildChunks(paragraphs, maxChars);

            _log.LogInformation(
                "Translating chapter {ChapterId}: {Chars} chars, {Chunks} chunk(s), {Src}->{Tgt}, worker {WorkerId}",
                msg.ChapterId, msg.CharCount, chunks.Count, srcLang, tgtLang, WorkerId);

            var sb = new StringBuilder();
            for (var i = 0; i < chunks.Count; i++)
            {
                var translated = await TranslateParagraphsAsync(chunks[i].Paragraphs, srcLang, tgtLang, ct);

                if (sb.Length > 0)
                    sb.Append(chunks[i].ContinuesPrevious ? " " : separator);
                sb.Append(string.Join(separator, translated));

                _log.LogInformation("Chapter {ChapterId}: chunk {N}/{Total} done",
                    msg.ChapterId, i + 1, chunks.Count);
            }

            await context.Publish(new TranslationCompletedMessage(
                msg.ChapterId, msg.TranslationId, msg.CorrelationId,
                sb.ToString(), _cfg["Ollama:Model"] ?? "hy-mt", "v2"));
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Translation failed for chapter {ChapterId}", msg.ChapterId);

            // Failed публикуем только когда ретраи исчерпаны
            var attempt = context.GetRetryAttempt();
            if (attempt >= MaxRetries)
            {
                await context.Publish(new TranslationFailedMessage(
                    msg.ChapterId, msg.TranslationId, msg.CorrelationId,
                    ex.Message, attempt + 1));
            }

            throw;
        }
        finally
        {
            await _lock.ReleaseAsync(lockKey, WorkerId);
        }
    }

    // ---------- перевод одного чанка с валидацией ----------

    private async Task<List<string>> TranslateParagraphsAsync(
        List<string> source, string srcLang, string tgtLang, CancellationToken ct)
    {
        var input = string.Join("\n\n", source);

        for (var attempt = 0; attempt < MaxModelAttempts; attempt++)
        {
            // 1-я попытка — параметры из конфига; дальше строже против зацикливания
            GenerationOverrides? ov = attempt switch
            {
                0 => null,
                1 => new GenerationOverrides(0.4, 1.10),
                _ => new GenerationOverrides(0.2, 1.15)
            };

            var res = await _ollama.GenerateAsync(BuildPrompt(input, tgtLang), ct, ov);
            var clean = OutputSanitizer.Clean(res.Text);
            var problem = Validate(input, clean, res.DoneReason, source.Count);

            if (problem is null)
                return source.Count == 1 ? new List<string> { clean } : SplitParagraphs(clean);

            _log.LogWarning(
                "Bad translation ({Problem}), attempt {A}/{Max}, {Paras} paragraph(s), {Src}->{Tgt}",
                problem, attempt + 1, MaxModelAttempts, source.Count, srcLang, tgtLang);
        }

        if (source.Count > 1)
        {
            _log.LogWarning("Falling back to paragraph-by-paragraph translation");
            var result = new List<string>(source.Count);
            foreach (var p in source)
                result.AddRange(await TranslateParagraphsAsync(new List<string> { p }, srcLang, tgtLang, ct));
            return result;
        }

        throw new InvalidOperationException(
            $"Model failed to produce a valid translation ({source[0].Length} chars).");
    }

    private static string? Validate(string input, string output, string? doneReason, int expectedParagraphs)
    {
        if (string.IsNullOrWhiteSpace(output)) return "empty";
        if (doneReason == "length") return "truncated (num_predict reached)";
        if (input.Length >= 200 && output.Length < input.Length * 0.2) return "output too short";
        if (IsLooping(output)) return "repetition loop";
        if (expectedParagraphs > 1 && SplitParagraphs(output).Count != expectedParagraphs)
            return $"paragraph count mismatch (expected {expectedParagraphs}, got {SplitParagraphs(output).Count})";
        return null;
    }

    private static bool IsLooping(string output)
    {
        var sentences = Regex.Split(output, @"(?<=[.!?…。！？])\s*|\n+")
            .Select(s => s.Trim())
            .Where(s => s.Length >= 12);

        return sentences.GroupBy(s => s).Any(g => g.Count() >= 4);
    }

    // ---------- промпт ----------

    // Родной формат Hunyuan-MT: короткий англоязычный шаблон. Список правил 1.8B-модели только мешает.
    private static string BuildPrompt(string text, string targetLanguage) =>
        $"Translate the following segment into {targetLanguage}, without additional explanation.\n\n{text}";

    // ---------- разбиение ----------

    private static (List<string> Paragraphs, string Separator) ParseParagraphs(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return (new List<string>(), "\n\n");

        var normalized = text.Replace("\r\n", "\n");

        var paras = Regex.Split(normalized, @"\n\s*\n")
            .Select(p => p.Trim()).Where(p => p.Length > 0).ToList();

        // Книги с абзацами через одиночный \n
        if (paras.Count == 1 && normalized.Contains('\n'))
        {
            paras = normalized.Split('\n')
                .Select(p => p.Trim()).Where(p => p.Length > 0).ToList();
            return (paras, "\n");
        }

        return (paras, "\n\n");
    }

    private static List<string> SplitParagraphs(string text) =>
        Regex.Split(text, @"\n\s*\n")
            .Select(p => p.Trim()).Where(p => p.Length > 0).ToList();

    private static List<Chunk> BuildChunks(List<string> paragraphs, int maxChars)
    {
        var chunks = new List<Chunk>();
        var current = new List<string>();
        var currentLen = 0;

        void Flush()
        {
            if (current.Count == 0) return;
            chunks.Add(new Chunk(current, false));
            current = new List<string>();
            currentLen = 0;
        }

        foreach (var p in paragraphs)
        {
            if (p.Length > maxChars)
            {
                Flush();
                var first = true;
                foreach (var piece in SplitLongParagraph(p, maxChars))
                {
                    chunks.Add(new Chunk(new List<string> { piece }, ContinuesPrevious: !first));
                    first = false;
                }
                continue;
            }

            if (currentLen + p.Length + 2 > maxChars && current.Count > 0)
                Flush();

            current.Add(p);
            currentLen += p.Length + 2;
        }

        Flush();
        return chunks;
    }

    private static IEnumerable<string> SplitLongParagraph(string paragraph, int maxChars)
    {
        var sentences = Regex.Split(paragraph, @"(?<=[.!?…])\s+|(?<=[。！？])");

        var current = new StringBuilder();
        foreach (var s in sentences)
        {
            if (current.Length + s.Length + 1 > maxChars && current.Length > 0)
            {
                yield return current.ToString().Trim();
                current.Clear();
            }
            if (current.Length > 0) current.Append(' ');
            current.Append(s);
        }
        if (current.Length > 0) yield return current.ToString().Trim();
    }
}