using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Translation.Queries;
using AIBookReader.Application.Translation.Queries.GetTranslation;
using AIBookReader.Contracts.Http.Translations;
using AIBookReader.Domain.Translation;
using FluentAssertions;
using NSubstitute;
using Xunit;
using TranslationEntity = AIBookReader.Domain.Translation.Translation;

namespace AIBookReader.Tests.Application;

public class GetTranslationQueryHandlerTests
{
    [Fact]
    public async Task Handle_CacheHit_DoesNotCallRepository()
    {
        var translations = Substitute.For<ITranslationRepository>();
        var cache = Substitute.For<ICacheService>();

        var cached = new TranslationDto(
            Guid.NewGuid(), Guid.NewGuid(), "ru", "Completed",
            "hi", "m", "v", 1, null, null, null);
        cache.GetAsync<TranslationDto>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(cached);

        var sut = new GetTranslationQueryHandler(translations, cache);

        var result = await sut.Handle(new GetTranslationQuery(Guid.NewGuid()), default);

        result.Should().Be(cached);
        await translations.DidNotReceive().GetByChapterIdAsync(
            Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_NotFound_ReturnsNull()
    {
        var translations = Substitute.For<ITranslationRepository>();
        var cache = Substitute.For<ICacheService>();

        cache.GetAsync<TranslationDto>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((TranslationDto?)null);
        translations.GetByChapterIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((TranslationEntity?)null);

        var sut = new GetTranslationQueryHandler(translations, cache);

        var result = await sut.Handle(new GetTranslationQuery(Guid.NewGuid()), default);

        result.Should().BeNull();
    }

    [Fact]
    public async Task Handle_Completed_CachesResult()
    {
        var translations = Substitute.For<ITranslationRepository>();
        var cache = Substitute.For<ICacheService>();

        cache.GetAsync<TranslationDto>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((TranslationDto?)null);

        var chapterId = Guid.NewGuid();
        var tr = TranslationEntity.Create(chapterId, "ru");
        tr.MarkProcessing("w");
        tr.Complete("done", "m", "v");
        translations.GetByChapterIdAsync(chapterId, Arg.Any<CancellationToken>()).Returns(tr);

        var sut = new GetTranslationQueryHandler(translations, cache);

        var result = await sut.Handle(new GetTranslationQuery(chapterId), default);

        result.Should().NotBeNull();
        result!.Status.Should().Be("Completed");
        await cache.Received(1).SetAsync(
            $"chapter:{chapterId}:translation",
            Arg.Any<TranslationDto>(),
            TimeSpan.FromMinutes(5),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Pending_DoesNotCache()
    {
        var translations = Substitute.For<ITranslationRepository>();
        var cache = Substitute.For<ICacheService>();

        cache.GetAsync<TranslationDto>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((TranslationDto?)null);

        var chapterId = Guid.NewGuid();
        var tr = TranslationEntity.Create(chapterId, "ru");
        translations.GetByChapterIdAsync(chapterId, Arg.Any<CancellationToken>()).Returns(tr);

        var sut = new GetTranslationQueryHandler(translations, cache);

        await sut.Handle(new GetTranslationQuery(chapterId), default);

        await cache.DidNotReceive().SetAsync(
            Arg.Any<string>(), Arg.Any<TranslationDto>(),
            Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>());
    }
}