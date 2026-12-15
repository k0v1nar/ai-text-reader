using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Domain.Catalog;
using MediatR;

namespace AIBookReader.Application.Catalog.Commands.ImportBook;

public sealed class ImportBookCommandHandler : IRequestHandler<ImportBookCommand, Guid>
{
    private readonly IBookRepository _books;
    private readonly IImportJobRepository _importJobs;
    private readonly IEnumerable<IBookParser> _parsers;
    private readonly IAuditLogger _audit;

    public ImportBookCommandHandler(
        IBookRepository books, IImportJobRepository importJobs,
        IEnumerable<IBookParser> parsers, IAuditLogger audit)
    {
        _books = books;
        _importJobs = importJobs;
        _parsers = parsers;
        _audit = audit;
    }

    public async Task<Guid> Handle(ImportBookCommand request, CancellationToken ct)
    {
        var parser = _parsers.FirstOrDefault(p => p.Format == request.SourceFormat)
                     ?? throw new InvalidOperationException($"Parser for {request.SourceFormat} not registered.");

        var book = Book.Create(
            request.Title, request.Author,
            request.OriginalLanguage, request.TargetLanguage,
            request.SourceFormat, request.UploadedByUserId);

        var importJob = ImportJob.Start(book.Id, request.SourceFormat, request.SplitRule);
        await _importJobs.AddAsync(importJob, ct);

        try
        {
            IReadOnlyList<ParsedChapter> parsed;
            try
            {
                parsed = parser.Parse(request.Content, request.SplitRule);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to parse book: {ex.Message}", ex);
            }

            if (parsed.Count == 0)
                throw new InvalidOperationException("No chapters were parsed from the file.");

            foreach (var ch in parsed)
                book.AddChapter(Chapter.Create(book.Id, ch.Number, ch.Title, ch.Text));

            book.MarkReady();

            await _books.AddAsync(book, ct);

            importJob.Complete();
            await _importJobs.UpdateAsync(importJob, ct);

            await _audit.LogAsync("Book", book.Id.ToString(), "book.imported",
                payloadJson: System.Text.Json.JsonSerializer.Serialize(new
                {
                    format = request.SourceFormat.ToString(),
                    chapters = parsed.Count
                }), ct: ct);

            return book.Id;
        }
        catch (Exception ex)
        {
            importJob.Fail(ex.Message);
            await _importJobs.UpdateAsync(importJob, ct);
            throw;
        }
    }
}