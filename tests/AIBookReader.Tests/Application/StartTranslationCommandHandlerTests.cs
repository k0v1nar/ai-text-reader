using AIBookReader.Application.Abstractions;
using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Application.Common.Exceptions;
using AIBookReader.Application.Translation.Commands;
using AIBookReader.Application.Translation.Commands.StartTranslation;
using AIBookReader.Contracts;
using AIBookReader.Domain;
using AIBookReader.Domain.Catalog;
using AIBookReader.Domain.Translation;
using FluentAssertions;
using NSubstitute;
using Xunit;
using TranslationEntity = AIBookReader.Domain.Translation.Translation;

namespace AIBookReader.Tests.Application;

public class StartTranslationCommandHandlerTests
{
    private static (IBookRepository, IChapterRepository, ITranslationRepository,
        ITranslationJobRepository, ITranslationQueue, ICacheService, IAuditLogger,
        StartTranslationCommandHandler) NewSut()
    {
        var books = Substitute.For<IBookRepository>();
        var chapters = Substitute.For<IChapterRepository>();
        var translations = Substitute.For<ITranslationRepository>();
        var jobs = Substitute.For<ITranslationJobRepository>();
        var queue = Substitute.For<ITranslationQueue>();
        var cache = Substitute.For<ICacheService>();
        var audit = Substitute.For<IAuditLogger>();

        var sut = new StartTranslationCommandHandler(
            books, translations, chapters, jobs, queue, cache, audit);

        return (books, chapters, translations, jobs, queue, cache, audit, sut);
    }

    private static Book NewBookWithChapters(int chaptersCount, params ChapterStatus[] statuses)
    {
        var book = Book.Create("Test", null, "en", "ru", SourceFormat.Txt, Guid.NewGuid());
        for (var i = 1; i <= chaptersCount; i++)
        {
            var ch = Chapter.Create(book.Id, i, $"Ch {i}", "text");
            if (i - 1 < statuses.Length)
            {
                switch (statuses[i - 1])
                {
                    case ChapterStatus.Translated: ch.MarkTranslated(); break;
                    case ChapterStatus.Failed: ch.MarkFailed(); break;
                    case ChapterStatus.Queued: ch.MarkQueued(); break;
                    case ChapterStatus.Processing: ch.MarkProcessing(); break;
                    case ChapterStatus.Canceled: ch.MarkCanceled(); break;
                }
            }
            book.AddChapter(ch);
        }
        book.MarkReady();
        return book;
    }

    [Fact]
    public async Task Handle_BookNotFound_ThrowsNotFound()
    {
        var (books, _, _, _, _, _, _, sut) = NewSut();
        books.GetByIdWithChaptersAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((Book?)null);

        var act = () => sut.Handle(new StartTranslationCommand(Guid.NewGuid()), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_BookWithNoChapters_ReturnsZero()
    {
        var (books, _, _, _, _, _, _, sut) = NewSut();
        var book = Book.Create("Empty", null, "en", "ru", SourceFormat.Txt, Guid.NewGuid());
        books.GetByIdWithChaptersAsync(book.Id, Arg.Any<CancellationToken>()).Returns(book);

        var count = await sut.Handle(new StartTranslationCommand(book.Id), default);

        count.Should().Be(0);
    }

    [Fact]
    public async Task Handle_AllTranslated_NoForce_ReturnsZero_DoesNotPublish()
    {
        var (books, _, translations, jobs, queue, _, _, sut) = NewSut();
        var book = NewBookWithChapters(2, ChapterStatus.Translated, ChapterStatus.Translated);

        books.GetByIdWithChaptersAsync(book.Id, Arg.Any<CancellationToken>()).Returns(book);

        var existing = book.Chapters.Select(c => TranslationEntity.Create(c.Id, "ru")).ToList();
        existing.ForEach(t => { t.MarkProcessing("w"); t.Complete("t", "m", "v"); });
        translations.GetByChapterIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(existing);

        var count = await sut.Handle(new StartTranslationCommand(book.Id, Force: false), default);

        count.Should().Be(0);
        await queue.DidNotReceive().PublishAsync(Arg.Any<TranslateChapterMessage>(), Arg.Any<CancellationToken>());
        await jobs.DidNotReceive().AddAsync(Arg.Any<TranslationJob>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_AllTranslated_WithForce_RequeuesAll()
    {
        var (books, chapters, translations, jobs, queue, _, _, sut) = NewSut();
        var book = NewBookWithChapters(2, ChapterStatus.Translated, ChapterStatus.Translated);

        books.GetByIdWithChaptersAsync(book.Id, Arg.Any<CancellationToken>()).Returns(book);

        var existing = book.Chapters.Select(c => TranslationEntity.Create(c.Id, "ru")).ToList();
        existing.ForEach(t => { t.MarkProcessing("w"); t.Complete("t", "m", "v"); });
        translations.GetByChapterIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(existing);

        var count = await sut.Handle(new StartTranslationCommand(book.Id, Force: true), default);

        count.Should().Be(2);
        await queue.Received(2).PublishAsync(Arg.Any<TranslateChapterMessage>(), Arg.Any<CancellationToken>());
        await jobs.Received(2).AddAsync(Arg.Any<TranslationJob>(), Arg.Any<CancellationToken>());
        await chapters.Received(2).UpdateAsync(Arg.Any<Chapter>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_QueuedOrProcessing_Skipped()
    {
        var (books, _, translations, jobs, queue, _, _, sut) = NewSut();
        var book = NewBookWithChapters(3,
            ChapterStatus.Queued, ChapterStatus.Processing, ChapterStatus.Imported);

        books.GetByIdWithChaptersAsync(book.Id, Arg.Any<CancellationToken>()).Returns(book);

        var existing = book.Chapters.Take(2).Select(c =>
        {
            var t = TranslationEntity.Create(c.Id, "ru");
            t.MarkQueued();
            if (c.Status == ChapterStatus.Processing) t.MarkProcessing("w");
            return t;
        }).ToList();
        translations.GetByChapterIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(existing);

        var count = await sut.Handle(new StartTranslationCommand(book.Id, Force: false), default);

        var expectedChapterId = book.Chapters.ElementAt(2).Id;

        count.Should().Be(1); // только Imported глава
        await queue.Received(1).PublishAsync(
            Arg.Is<TranslateChapterMessage>(m => m.ChapterId == expectedChapterId),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_EnqueuesWithCorrectLanguages()
    {
        var (books, _, translations, jobs, queue, _, _, sut) = NewSut();
        var book = NewBookWithChapters(1); // en -> ru
        books.GetByIdWithChaptersAsync(book.Id, Arg.Any<CancellationToken>()).Returns(book);
        translations.GetByChapterIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<TranslationEntity>());

        await sut.Handle(new StartTranslationCommand(book.Id), default);

        await queue.Received(1).PublishAsync(
            Arg.Is<TranslateChapterMessage>(m =>
                m.SourceLanguage == "en" && m.TargetLanguage == "ru"),
            Arg.Any<CancellationToken>());
    }
}