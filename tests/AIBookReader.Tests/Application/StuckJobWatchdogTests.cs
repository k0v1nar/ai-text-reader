using AIBookReader.Api.Workers;
using AIBookReader.Application.Abstractions;
using AIBookReader.Contracts;
using AIBookReader.Domain;
using AIBookReader.Domain.Catalog;
using AIBookReader.Domain.Translation;
using AIBookReader.Infrastructure.Persistence;
using AIBookReader.Tests.Helpers;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using System.Reflection;
using Xunit;
using TranslationEntity = AIBookReader.Domain.Translation.Translation;

namespace AIBookReader.Tests.Application;

public class StuckJobWatchdogTests
{
    private static readonly MethodInfo SweepMethod =
        typeof(StuckJobWatchdog).GetMethod("SweepAsync", BindingFlags.NonPublic | BindingFlags.Instance)!;

    private static (
        AppDbContext db,
        ITranslationQueue queue,
        ICacheService cache,
        StuckJobWatchdog sut,
        HubMock hub) NewSut()
    {
        var db = TestDb.Create();
        var queue = Substitute.For<ITranslationQueue>();
        var cache = Substitute.For<ICacheService>();
        var hub = new HubMock();

        var services = new ServiceCollection();
        services.AddSingleton<IAppDbContext>(db);
        services.AddSingleton<ITranslationQueue>(queue);
        services.AddSingleton<ICacheService>(cache);
        var provider = services.BuildServiceProvider();
        var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        var sut = new StuckJobWatchdog(
            scopeFactory, hub.Context, NullLogger<StuckJobWatchdog>.Instance);

        return (db, queue, cache, sut, hub);
    }

    private static async Task SweepAsync(StuckJobWatchdog sut) =>
        await (Task)SweepMethod.Invoke(sut, new object[] { CancellationToken.None })!;

    [Fact]
    public async Task Sweep_NoStuckTranslations_DoesNothing()
    {
        var (_, queue, _, sut, hub) = NewSut();

        await SweepAsync(sut);

        await queue.DidNotReceive().PublishAsync(Arg.Any<TranslateChapterMessage>(), Arg.Any<CancellationToken>());
        await hub.Clients.Admin.DidNotReceive().SendCoreAsync(
            Arg.Any<string>(), Arg.Any<object?[]>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Sweep_ProcessingStuck_RequeuedAndPublished()
    {
        var (db, queue, cache, sut, hub) = NewSut();

        var book = Book.Create("B", null, "en", "ru", SourceFormat.Txt, Guid.NewGuid());
        var chapter = Chapter.Create(book.Id, 1, null, "hello");
        chapter.MarkProcessing();
        book.AddChapter(chapter);
        book.MarkReady();
        book.StartTranslation();

        var tr = TranslationEntity.Create(chapter.Id, "ru");
        tr.MarkProcessing("dead-worker");

        db.Books.Add(book);
        db.Translations.Add(tr);
        await db.SaveChangesAsync();

        // эмулируем «зависло 70 минут назад»
        TestDb.SetProperty(tr, "StartedAt", DateTime.UtcNow.AddMinutes(-70));
        await db.SaveChangesAsync();

        await SweepAsync(sut);

        var reloadedTr = await db.Translations.AsNoTracking().FirstAsync(t => t.Id == tr.Id);
        var reloadedCh = await db.Chapters.AsNoTracking().FirstAsync(c => c.Id == chapter.Id);

        reloadedTr.Status.Should().Be(TranslationStatus.Queued);
        reloadedTr.AttemptCount.Should().Be(0);
        reloadedCh.Status.Should().Be(ChapterStatus.Queued);

        await queue.Received(1).PublishAsync(
            Arg.Is<TranslateChapterMessage>(m => m.ChapterId == chapter.Id),
            Arg.Any<CancellationToken>());
        await cache.Received(1).RemoveAsync(
            $"chapter:{chapter.Id}:translation", Arg.Any<CancellationToken>());
        await hub.Clients.Admin.Received(1).SendCoreAsync(
            "QueueChanged", Arg.Is<object?[]>(a => a.Length == 0), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Sweep_QueuedStuck_RequeuedAndPublished()
    {
        var (db, queue, cache, sut, hub) = NewSut();

        var book = Book.Create("B", null, "en", "ru", SourceFormat.Txt, Guid.NewGuid());
        var chapter = Chapter.Create(book.Id, 1, null, "hello");
        chapter.MarkQueued();
        book.AddChapter(chapter);
        book.MarkReady();
        book.StartTranslation();

        var tr = TranslationEntity.Create(chapter.Id, "ru");
        tr.MarkQueued();

        db.Books.Add(book);
        db.Translations.Add(tr);
        await db.SaveChangesAsync();

        TestDb.SetProperty(tr, "UpdatedAt", DateTime.UtcNow.AddMinutes(-40));
        await db.SaveChangesAsync();

        await SweepAsync(sut);

        await queue.Received(1).PublishAsync(
            Arg.Is<TranslateChapterMessage>(m => m.ChapterId == chapter.Id),
            Arg.Any<CancellationToken>());
        await hub.Clients.Admin.Received(1).SendCoreAsync(
            "QueueChanged", Arg.Is<object?[]>(a => a.Length == 0), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Sweep_CanceledChapter_Skipped()
    {
        var (db, queue, _, sut, _) = NewSut();

        var book = Book.Create("B", null, "en", "ru", SourceFormat.Txt, Guid.NewGuid());
        var chapter = Chapter.Create(book.Id, 1, null, "hello");
        chapter.MarkCanceled();
        book.AddChapter(chapter);
        book.MarkReady();

        var tr = TranslationEntity.Create(chapter.Id, "ru");
        tr.MarkProcessing("w");
        tr.Cancel();

        db.Books.Add(book);
        db.Translations.Add(tr);
        await db.SaveChangesAsync();

        TestDb.SetProperty(tr, "StartedAt", DateTime.UtcNow.AddMinutes(-70));
        await db.SaveChangesAsync();

        await SweepAsync(sut);

        await queue.DidNotReceive().PublishAsync(
            Arg.Any<TranslateChapterMessage>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Sweep_TranslatedChapter_Skipped()
    {
        var (db, queue, _, sut, _) = NewSut();

        var book = Book.Create("B", null, "en", "ru", SourceFormat.Txt, Guid.NewGuid());
        var chapter = Chapter.Create(book.Id, 1, null, "hello");
        chapter.MarkTranslated();
        book.AddChapter(chapter);
        book.MarkReady();

        var tr = TranslationEntity.Create(chapter.Id, "ru");
        tr.MarkProcessing("w");
        tr.Complete("done", "m", "v");

        db.Books.Add(book);
        db.Translations.Add(tr);
        await db.SaveChangesAsync();

        TestDb.SetProperty(tr, "StartedAt", DateTime.UtcNow.AddMinutes(-70));
        await db.SaveChangesAsync();

        await SweepAsync(sut);

        await queue.DidNotReceive().PublishAsync(
            Arg.Any<TranslateChapterMessage>(), Arg.Any<CancellationToken>());
    }
}