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

public class TranslationFailedConsumerTests
{
    private static (AppDbContext db, ICacheService cache, TranslationFailedConsumer sut, HubMock hub) NewSut()
    {
        var db = TestDb.Create();
        var cache = Substitute.For<ICacheService>();
        var hub = new HubMock();
        var sut = new TranslationFailedConsumer(
            db, cache, hub.Context, NullLogger<TranslationFailedConsumer>.Instance);
        return (db, cache, sut, hub);
    }

    private static ConsumeContext<TranslationFailedMessage> Ctx(TranslationFailedMessage msg)
    {
        var ctx = Substitute.For<ConsumeContext<TranslationFailedMessage>>();
        ctx.Message.Returns(msg);
        ctx.CancellationToken.Returns(CancellationToken.None);
        return ctx;
    }

    [Fact]
    public async Task Consume_NotFound_ReturnsEarly()
    {
        var (_, cache, sut, hub) = NewSut();

        await sut.Consume(Ctx(new TranslationFailedMessage(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "err", 1)));

        await cache.DidNotReceive().RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        await hub.Clients.Admin.DidNotReceive().SendCoreAsync(
            Arg.Any<string>(), Arg.Any<object?[]>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Consume_AlreadyFailed_Ignored()
    {
        var (db, cache, sut, _) = NewSut();
        var book = Book.Create("B", null, "en", "ru", SourceFormat.Txt, Guid.NewGuid());
        var chapter = Chapter.Create(book.Id, 1, null, "hello");
        chapter.MarkFailed();
        book.AddChapter(chapter);
        book.MarkReady();

        var tr = TranslationEntity.Create(chapter.Id, "ru");
        tr.MarkProcessing("w");
        tr.Fail("first error");

        db.Books.Add(book);
        db.Translations.Add(tr);
        await db.SaveChangesAsync();

        await sut.Consume(Ctx(new TranslationFailedMessage(
            chapter.Id, tr.Id, Guid.NewGuid(), "second error", 2)));

        var reloaded = await db.Translations.AsNoTracking().FirstAsync(t => t.Id == tr.Id);
        reloaded.ErrorMessage.Should().Be("first error");
        await cache.DidNotReceive().RemoveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Consume_HappyPath_FailsRecalcBookInvalidatesCacheNotifies()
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

        await sut.Consume(Ctx(new TranslationFailedMessage(
            chapter.Id, tr.Id, Guid.NewGuid(), "ollama timeout", 1)));

        var reloadedTr = await db.Translations.AsNoTracking().FirstAsync(t => t.Id == tr.Id);
        var reloadedCh = await db.Chapters.AsNoTracking().FirstAsync(c => c.Id == chapter.Id);
        var reloadedBook = await db.Books.AsNoTracking().Include(b => b.Chapters)
            .FirstAsync(b => b.Id == book.Id);

        reloadedTr.Status.Should().Be(TranslationStatus.Failed);
        reloadedTr.ErrorMessage.Should().Be("ollama timeout");
        reloadedCh.Status.Should().Be(ChapterStatus.Failed);
        reloadedBook.Status.Should().Be(BookStatus.Failed);

        await cache.Received(1).RemoveAsync(
            $"chapter:{chapter.Id}:translation", Arg.Any<CancellationToken>());

        await hub.Clients.Chapter.Received(1).SendCoreAsync(
            "TranslationFailed",
            Arg.Is<object?[]>(a => a.Length == 3),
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