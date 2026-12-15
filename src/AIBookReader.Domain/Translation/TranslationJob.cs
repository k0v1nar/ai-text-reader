using AIBookReader.Domain.Common;

namespace AIBookReader.Domain.Translation;

public class TranslationJob : Entity<Guid>
{
    public Guid TranslationId { get; private set; }
    public Guid CorrelationId { get; private set; }
    public DateTime EnqueuedAt { get; private set; } = DateTime.UtcNow;
    public int Priority { get; private set; }
    public JobState State { get; private set; } = JobState.Queued;

    private TranslationJob() { }

    public static TranslationJob Enqueue(Guid translationId, int priority = 0) =>
        new()
        {
            Id = Guid.NewGuid(),
            TranslationId = translationId,
            CorrelationId = Guid.NewGuid(),
            EnqueuedAt = DateTime.UtcNow,
            Priority = priority,
            State = JobState.Queued
        };

    public void MarkInFlight() { State = JobState.InFlight; Touch(); }
    public void MarkDone() { State = JobState.Done; Touch(); }
    public void MarkDead() { State = JobState.Dead; Touch(); }
}