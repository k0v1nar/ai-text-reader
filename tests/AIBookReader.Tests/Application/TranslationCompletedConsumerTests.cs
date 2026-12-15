using AIBookReader.Api.Consumers;
using AIBookReader.Application.Abstractions;
using AIBookReader.Contracts;
using AIBookReader.Domain;
using AIBookReader.Domain.Catalog;
using AIBookReader.Domain.Translation;
using AIBookReader.Infrastructure.Persistence;
using AIBookReader.Tests.Helpers;
using FluentAssertions;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;
using TranslationEntity = AIBookReader.Domain.Translation.Translation;

namespace AIBookReader.Tests.Application;

public class TranslationCompletedConsumerTests
{
    private static (AppDbContext db, ICacheService cache, TranslationCompletedConsumer sut, HubMock hub) NewSut()
    {
        var db = TestDb.Create();
        var cache = Substitute.For<ICacheService>();
        var hub = new HubMock();
        var sut = new TranslationCompletedConsumer(
            db, cache, hub.Context, NullLogger<TranslationCompletedConsumer>.Instance);
        return (db, cache, sut, hub);
    }

    private static ConsumeContext<TranslationCompletedMessage> Ctx(TranslationCompletedMessage msg)
    {
        var ctx = Substitute.For<ConsumeContext<TranslationCompletedMessage>>();
        ctx.Message.Returns(msg);
        ctx.CancellationToken.Returns(CancellationToken.None);
        return ctx;
    }

    [Fact]
    public async Task Consume_NotFound_ReturnsEarly()
    {
        var (_, cache, sut, hub) = NewSut();

        await sut.Consume(Ctx(new TranslationCompletedMessage(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "done", "m", "v")));

        await cache.DidNotReceive().RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        await hub.Clients.Admin.DidNotReceive().SendCoreAsync(
            Arg.Any<string>(), Arg.Any<object?[]>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Consume_AlreadyCompleted_Ignored()
    {
        var (db, cache, sut, _) = NewSut();
        var book = Book.Create("B", null, "en", "ru", SourceFormat.Txt, Guid.NewGuid());
        var chapter = Chapter.Create(book.Id, 1, null, "hello");
        chapter.MarkTranslated();
        book.AddChapter(chapter);
        book.MarkReady();
        book.StartTranslation();

        var tr = TranslationEntity.Create(chapter.Id, "ru");
        tr.MarkProcessing("w");
        tr.Complete("first", "m", "v1");

        db.Books.Add(book);
        db.Translations.Add(tr);
        await db.SaveChangesAsync();

        await sut.Consume(Ctx(new TranslationCompletedMessage(
            chapter.Id, tr.Id, Guid.NewGuid(), "second", "m", "v2")));

        var reloaded = await db.Translations.AsNoTracking().FirstAsync(t => t.Id == tr.Id);
        reloaded.TranslatedText.Should().Be("first"); // не перезаписан
        await cache.DidNotReceive().RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Consume_HappyPath_CompletesRecalcBookInvalidatesCacheNotifies()
    {
        var (db, cache, sut, hub) = NewSut();
        var book = Book.Create("B", null, "en", "ru", SourceFormat.Txt, Guid.NewGuid());
        var chapter = Chapter.Create(book.Id, 1, null, "hello");
        chapter.MarkProcessing();
        book.AddChapter(chapter);
        book.MarkReady();
        book.StartTranslation();

        var tr = TranslationEntity.Create(chapter.Id, "ru");
        tr.MarkProcessing("worker-1");

        db.Books.Add(book);
        db.Translations.Add(tr);
        await db.SaveChangesAsync();

        await sut.Consume(Ctx(new TranslationCompletedMessage(
            chapter.Id, tr.Id, Guid.NewGuid(), "translated", "hy-mt2", "v2")));

        var reloadedTr = await db.Translations.AsNoTracking().FirstAsync(t => t.Id == tr.Id);
        var reloadedCh = await db.Chapters.AsNoTracking().FirstAsync(c => c.Id == chapter.Id);
        var reloadedBook = await db.Books.AsNoTracking().Include(b => b.Chapters)
            .FirstAsync(b => b.Id == book.Id);

        reloadedTr.Status.Should().Be(TranslationStatus.Completed);
        reloadedTr.TranslatedText.Should().Be("translated");
        reloadedCh.Status.Should().Be(ChapterStatus.Translated);
        reloadedBook.Status.Should().Be(BookStatus.Translated);

        await cache.Received(1).RemoveAsync(
            $"chapter:{chapter.Id}:translation", Arg.Any<CancellationToken>());

        await hub.Clients.Chapter.Received(1).SendCoreAsync(
            "TranslationCompleted",
            Arg.Is<object?[]>(a => a.Length == 2),
            Arg.Any<CancellationToken>());
        await hub.Clients.Book.Received(1).SendCoreAsync(
            "BookStatusChanged",
            Arg.Is<object?[]>(a => a.Length == 1),
            Arg.Any<CancellationToken>());
        await hub.Clients.Admin.Received(1).SendCoreAsync(
            "QueueChanged",
            Arg.Is<object?[]>(a => a.Length == 0),
            Arg.Any<CancellationToken>());
    }
}