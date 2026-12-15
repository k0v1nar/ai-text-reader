using AIBookReader.Domain;
using MediatR;

namespace AIBookReader.Application.Catalog.Commands.ImportBook;

public sealed record ImportBookCommand(
    string Title,
    string? Author,
    string OriginalLanguage,
    string TargetLanguage,
    SourceFormat SourceFormat,
    string? SplitRule,
    Stream Content,
    Guid UploadedByUserId) : IRequest<Guid>;