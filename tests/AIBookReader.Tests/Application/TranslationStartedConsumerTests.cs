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

public class TranslationStartedConsumerTests
{
    private static (AppDbContext db, TranslationStartedConsumer sut, HubMock hub) NewSut()
    {
        var db = TestDb.Create();
        var hub = new HubMock();
        var sut = new TranslationStartedConsumer(
            db, hub.Context, NullLogger<TranslationStartedConsumer>.Instance);
        return (db, sut, hub);
    }

    private static ConsumeContext<TranslationStartedMessage> Ctx(TranslationStartedMessage msg)
    {
        var ctx = Substitute.For<ConsumeContext<TranslationStartedMessage>>();
        ctx.Message.Returns(msg);
        ctx.CancellationToken.Returns(CancellationToken.None);
        return ctx;
    }

    private static (Book book, Chapter chapter, TranslationEntity tr)
        SeedBookWithTranslation(AppDbContext db, TranslationStatus translationStatus = TranslationStatus.Queued)
    {
        var book = Book.Create("B", null, "en", "ru", SourceFormat.Txt, Guid.NewGuid());
        var chapter = Chapter.Create(book.Id, 1, null, "hello");
        book.AddChapter(chapter);
        book.MarkReady();
        book.StartTranslation();

        var tr = TranslationEntity.Create(chapter.Id, "ru");
        if (translationStatus >= TranslationStatus.Queued) tr.MarkQueued();

        db.Books.Add(book);
        db.Translations.Add(tr);
        db.SaveChanges();
        return (book, chapter, tr);
    }

    [Fact]
    public async Task Consume_TranslationNotFound_ReturnsEarly()
    {
        var (_, sut, hub) = NewSut();

        await sut.Consume(Ctx(new TranslationStartedMessage(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "w")));

        await hub.Clients.Admin.DidNotReceive().SendCoreAsync(
            Arg.Any<string>(), Arg.Any<object?[]>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Consume_AlreadyProcessing_Ignored()
    {
        var (db, sut, hub) = NewSut();
        var (_, chapter, tr) = SeedBookWithTranslation(db);
        tr.MarkProcessing("w");
        await db.SaveChangesAsync();

        await sut.Consume(Ctx(new TranslationStartedMessage(
            chapter.Id, tr.Id, Guid.NewGuid(), "worker-2")));

        tr.AttemptCount.Should().Be(1); // не увеличился повторно
        await hub.Clients.Admin.DidNotReceive().SendCoreAsync(
            Arg.Any<string>(), Arg.Any<object?[]>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Consume_AlreadyCompleted_Ignored()
    {
        var (db, sut, hub) = NewSut();
        var (_, chapter, tr) = SeedBookWithTranslation(db);
        tr.MarkProcessing("w");
        tr.Complete("done", "m", "v");
        await db.SaveChangesAsync();

        await sut.Consume(Ctx(new TranslationStartedMessage(
            chapter.Id, tr.Id, Guid.NewGuid(), "worker-2")));

        tr.Status.Should().Be(TranslationStatus.Completed);
        await hub.Clients.Admin.DidNotReceive().SendCoreAsync(
            Arg.Any<string>(), Arg.Any<object?[]>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Consume_HappyPath_MarksProcessingAndNotifies()
    {
        var (db, sut, hub) = NewSut();
        var (_, chapter, tr) = SeedBookWithTranslation(db);

        await sut.Consume(Ctx(new TranslationStartedMessage(
            chapter.Id, tr.Id, Guid.NewGuid(), "worker-1")));

        var reloadedTr = await db.Translations.AsNoTracking().FirstAsync(t => t.Id == tr.Id);
        var reloadedCh = await db.Chapters.AsNoTracking().FirstAsync(c => c.Id == chapter.Id);

        reloadedTr.Status.Should().Be(TranslationStatus.Processing);
        reloadedTr.AttemptCount.Should().Be(1);
        reloadedTr.LockedBy.Should().Be("worker-1");
        reloadedCh.Status.Should().Be(ChapterStatus.Processing);

        await hub.Clients.Admin.Received(1).SendCoreAsync(
            "QueueChanged",
            Arg.Is<object?[]>(a => a.Length == 0),
            Arg.Any<CancellationToken>());
    }
}