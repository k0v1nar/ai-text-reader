using FluentValidation;

namespace AIBookReader.Application.Translation.Commands.StartTranslation;

public sealed class StartTranslationCommandValidator : AbstractValidator<StartTranslationCommand>
{
    public StartTranslationCommandValidator()
    {
        RuleFor(x => x.BookId).NotEmpty();
    }
}