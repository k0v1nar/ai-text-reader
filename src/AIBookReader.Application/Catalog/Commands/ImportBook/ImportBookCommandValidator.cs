using FluentValidation;

namespace AIBookReader.Application.Catalog.Commands.ImportBook;

public sealed class ImportBookCommandValidator : AbstractValidator<ImportBookCommand>
{
    public ImportBookCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(500);
        RuleFor(x => x.OriginalLanguage).NotEmpty().MaximumLength(8);
        RuleFor(x => x.TargetLanguage).NotEmpty().MaximumLength(8);
        RuleFor(x => x.Content).NotNull();
    }
}