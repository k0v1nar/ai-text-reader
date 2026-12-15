using MediatR;

namespace AIBookReader.Application.Translation.Commands.StartTranslation;

public sealed record StartTranslationCommand(Guid BookId, bool Force = false) : IRequest<int>;