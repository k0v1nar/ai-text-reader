using AIBookReader.Domain.Common;

namespace AIBookReader.Domain.Translation;

public class Translation : Entity<Guid>
{
    public Guid ChapterId { get; private set; }
    public string TargetLanguage { get; private set; } = "ru";
    public TranslationStatus Status { get; private set; } = TranslationStatus.Pending;
    public string? TranslatedText { get; private set; }
    public string? ModelName { get; private set; }
    public string? PromptVersion { get; private set; }
    public int AttemptCount { get; private set; }
    public string? ErrorMessage { get; private set; }
    public DateTime? StartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public string? LockedBy { get; private set; }
    public DateTime? LockedAt { get; private set; }

    private Translation() { }

    public static Translation Create(Guid chapterId, string targetLanguage = "ru") =>
        new() { Id = Guid.NewGuid(), ChapterId = chapterId, TargetLanguage = targetLanguage };

    public void MarkQueued() { Status = TranslationStatus.Queued; Touch(); }

    public void MarkProcessing(string workerId)
    {
        Status = TranslationStatus.Processing;
        AttemptCount++;
        StartedAt = DateTime.UtcNow;
        LockedBy = workerId;
        LockedAt = DateTime.UtcNow;
        ErrorMessage = null;
        Touch();
    }

    public void Complete(string text, string modelName, string promptVersion)
    {
        Status = TranslationStatus.Completed;
        TranslatedText = text;
        ModelName = modelName;
        PromptVersion = promptVersion;
        CompletedAt = DateTime.UtcNow;
        LockedBy = null;
        LockedAt = null;
        Touch();
    }

    public void Fail(string error)
    {
        Status = TranslationStatus.Failed;
        ErrorMessage = error;
        LockedBy = null;
        LockedAt = null;
        Touch();
    }

    public void EditTranslatedText(string text)
    {
        TranslatedText = text;
        Touch();
    }

    public void Cancel()
    {
        Status = TranslationStatus.Canceled;
        LockedBy = null;
        LockedAt = null;
        Touch();
    }

    public void ResetForRegeneration()
    {
        Status = TranslationStatus.Pending;
        AttemptCount = 0;
        TranslatedText = null;
        ErrorMessage = null;
        StartedAt = null;
        CompletedAt = null;
        LockedBy = null;
        LockedAt = null;
        Touch();
    }
}