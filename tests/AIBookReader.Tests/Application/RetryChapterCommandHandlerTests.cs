using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Application.Common.Exceptions;
using AIBookReader.Application.Translation.Commands;
using AIBookReader.Application.Translation.Commands.RetryChapter;
using AIBookReader.Contracts;
using AIBookReader.Domain;
using AIBookReader.Domain.Catalog;
using AIBookReader.Domain.Translation;
using FluentAssertions;
using NSubstitute;
using Xunit;
using TranslationEntity = AIBookReader.Domain.Translation.Translation;

namespace AIBookReader.Tests.Application;

public class RetryChapterCommandHandlerTests
{
    private static (IChapterRepository, IBookRepository, ITranslationRepository,
        ITranslationJobRepository, ITranslationQueue, ICacheService, IAuditLogger,
        RetryChapterCommandHandler) NewSut()
    {
        var chapters = Substitute.For<IChapterRepository>();
        var books = Substitute.For<IBookRepository>();
        var translations = Substitute.For<ITranslationRepository>();
        var jobs = Substitute.For<ITranslationJobRepository>();
        var queue = Substitute.For<ITranslationQueue>();
        var cache = Substitute.For<ICacheService>();
        var audit = Substitute.For<IAuditLogger>();

        var sut = new RetryChapterCommandHandler(
            chapters, books, translations, jobs, queue, cache, audit);

        return (chapters, books, translations, jobs, queue, cache, audit, sut);
    }

    [Fact]
    public async Task Handle_ChapterNotFound_Throws()
    {
        var (chapters, _, _, _, _, _, _, sut) = NewSut();
        chapters.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((Chapter?)null);

        var act = () => sut.Handle(new RetryChapterCommand(Guid.NewGuid()), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_NoExistingTranslation_CreatesAndPublishes()
    {
        var (chapters, books, translations, jobs, queue, _, _, sut) = NewSut();
        var book = Book.Create("B", null, "en", "ru", SourceFormat.Txt, Guid.NewGuid());
        var ch = Chapter.Create(book.Id, 1, null, "hello");
        book.AddChapter(ch);
        book.MarkReady();

        chapters.GetByIdAsync(ch.Id, Arg.Any<CancellationToken>()).Returns(ch);
        books.GetByIdWithChaptersAsync(book.Id, Arg.Any<CancellationToken>()).Returns(book);
        translations.GetByChapterIdAsync(ch.Id, Arg.Any<CancellationToken>())
            .Returns((TranslationEntity?)null);

        await sut.Handle(new RetryChapterCommand(ch.Id), default);

        await translations.Received(1).AddAsync(
            Arg.Is<TranslationEntity>(t => t.ChapterId == ch.Id && t.Status == TranslationStatus.Queued),
            Arg.Any<CancellationToken>());
        await jobs.Received(1).AddAsync(Arg.Any<TranslationJob>(), Arg.Any<CancellationToken>());
        await queue.Received(1).PublishAsync(
            Arg.Is<TranslateChapterMessage>(m => m.ChapterId == ch.Id && m.SourceLanguage == "en"),
            Arg.Any<CancellationToken>());
        ch.Status.Should().Be(ChapterStatus.Queued);
    }

    [Fact]
    public async Task Handle_ExistingTranslation_ResetForRegeneration()
    {
        var (chapters, books, translations, jobs, queue, _, _, sut) = NewSut();
        var book = Book.Create("B", null, "en", "ru", SourceFormat.Txt, Guid.NewGuid());
        var ch = Chapter.Create(book.Id, 1, null, "hello");
        book.AddChapter(ch);
        book.MarkReady();

        var tr = TranslationEntity.Create(ch.Id, "ru");
        tr.MarkProcessing("w");
        tr.Complete("old", "m", "v");

        chapters.GetByIdAsync(ch.Id, Arg.Any<CancellationToken>()).Returns(ch);
        books.GetByIdWithChaptersAsync(book.Id, Arg.Any<CancellationToken>()).Returns(book);
        translations.GetByChapterIdAsync(ch.Id, Arg.Any<CancellationToken>()).Returns(tr);

        await sut.Handle(new RetryChapterCommand(ch.Id), default);

        tr.Status.Should().Be(TranslationStatus.Queued);
        tr.AttemptCount.Should().Be(0);
        tr.TranslatedText.Should().BeNull();
        await queue.Received(1).PublishAsync(Arg.Any<TranslateChapterMessage>(), Arg.Any<CancellationToken>());
    }
}