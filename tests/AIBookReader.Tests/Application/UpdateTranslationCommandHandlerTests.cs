using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Application.Common.Exceptions;
using AIBookReader.Application.Translation.Commands;
using AIBookReader.Application.Translation.Commands.UpdateTranslation;
using FluentAssertions;
using NSubstitute;
using Xunit;
using TranslationEntity = AIBookReader.Domain.Translation.Translation;

namespace AIBookReader.Tests.Application;

public class UpdateTranslationCommandHandlerTests
{
    [Fact]
    public async Task Handle_NotFound_Throws()
    {
        var translations = Substitute.For<ITranslationRepository>();
        translations.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((TranslationEntity?)null);

        var sut = new UpdateTranslationCommandHandler(
            translations, Substitute.For<ICacheService>(), Substitute.For<IAuditLogger>());

        var act = () => sut.Handle(new UpdateTranslationCommand(Guid.NewGuid(), "new"), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_HappyPath_EditsTextInvalidatesCache()
    {
        var translations = Substitute.For<ITranslationRepository>();
        var cache = Substitute.For<ICacheService>();
        var audit = Substitute.For<IAuditLogger>();

        var chapterId = Guid.NewGuid();
        var tr = TranslationEntity.Create(chapterId, "ru");
        tr.MarkProcessing("w");
        tr.Complete("old", "m", "v");

        translations.GetByIdAsync(tr.Id, Arg.Any<CancellationToken>()).Returns(tr);

        var sut = new UpdateTranslationCommandHandler(translations, cache, audit);

        await sut.Handle(new UpdateTranslationCommand(tr.Id, "manual text"), default);

        tr.TranslatedText.Should().Be("manual text");
        await translations.Received(1).UpdateAsync(tr, Arg.Any<CancellationToken>());
        await cache.Received(1).RemoveAsync(
            $"chapter:{chapterId}:translation", Arg.Any<CancellationToken>());
        await audit.Received(1).LogAsync(
            "Translation", tr.Id.ToString(), "translation.edited", null, Arg.Any<CancellationToken>());
    }
}