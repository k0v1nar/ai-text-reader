using AIBookReader.Domain;
using AIBookReader.Domain.Translation;
using FluentAssertions;
using Xunit;

namespace AIBookReader.Tests.Domain;

public class TranslationStateTests
{
    [Fact]
    public void Create_IsPendingWithZeroAttempts()
    {
        var tr = Translation.Create(Guid.NewGuid(), "ru");

        tr.Status.Should().Be(TranslationStatus.Pending);
        tr.AttemptCount.Should().Be(0);
        tr.TranslatedText.Should().BeNull();
        tr.TargetLanguage.Should().Be("ru");
    }

    [Fact]
    public void MarkProcessing_IncrementsAttemptsAndSetsLock()
    {
        var tr = Translation.Create(Guid.NewGuid(), "ru");
        tr.MarkProcessing("worker-1");

        tr.Status.Should().Be(TranslationStatus.Processing);
        tr.AttemptCount.Should().Be(1);
        tr.LockedBy.Should().Be("worker-1");
        tr.StartedAt.Should().NotBeNull();
    }

    [Fact]
    public void Complete_SetsTextAndModelAndReleasesLock()
    {
        var tr = Translation.Create(Guid.NewGuid(), "ru");
        tr.MarkProcessing("worker-1");
        tr.Complete("перевод", "hy-mt2", "v1");

        tr.Status.Should().Be(TranslationStatus.Completed);
        tr.TranslatedText.Should().Be("перевод");
        tr.ModelName.Should().Be("hy-mt2");
        tr.PromptVersion.Should().Be("v1");
        tr.CompletedAt.Should().NotBeNull();
        tr.LockedBy.Should().BeNull();
    }

    [Fact]
    public void Fail_SetsErrorAndReleasesLock()
    {
        var tr = Translation.Create(Guid.NewGuid(), "ru");
        tr.MarkProcessing("worker-1");
        tr.Fail("ollama timeout");

        tr.Status.Should().Be(TranslationStatus.Failed);
        tr.ErrorMessage.Should().Be("ollama timeout");
        tr.LockedBy.Should().BeNull();
    }

    [Fact]
    public void ResetForRegeneration_ClearsAllFields()
    {
        var tr = Translation.Create(Guid.NewGuid(), "ru");
        tr.MarkProcessing("worker-1");
        tr.Complete("перевод", "hy-mt2", "v1");
        tr.Fail("some error");

        tr.ResetForRegeneration();

        tr.Status.Should().Be(TranslationStatus.Pending);
        tr.AttemptCount.Should().Be(0);
        tr.TranslatedText.Should().BeNull();
        tr.ErrorMessage.Should().BeNull();
        tr.StartedAt.Should().BeNull();
        tr.CompletedAt.Should().BeNull();
        tr.LockedBy.Should().BeNull();
    }

    [Fact]
    public void Cancel_SetsStatusCanceled()
    {
        var tr = Translation.Create(Guid.NewGuid(), "ru");
        tr.Cancel();
        tr.Status.Should().Be(TranslationStatus.Canceled);
    }
}