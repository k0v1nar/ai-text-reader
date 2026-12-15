using AIBookReader.Domain.Common;

namespace AIBookReader.Domain.Library;

public class UserBook : Entity<Guid>
{
    public Guid UserId { get; private set; }
    public Guid BookId { get; private set; }
    public DateTime AddedAt { get; private set; } = DateTime.UtcNow;
    public DownloadMode DownloadMode { get; private set; } = DownloadMode.Hybrid;
    public Guid? LastReadChapterId { get; private set; }
    public string? LastReadPosition { get; private set; }
    public string SyncToken { get; private set; } = Guid.NewGuid().ToString("N");

    private UserBook() { }

    public static UserBook Add(Guid userId, Guid bookId) =>
        new() { Id = Guid.NewGuid(), UserId = userId, BookId = bookId, AddedAt = DateTime.UtcNow };

    public void SetProgress(Guid chapterId, string? position)
    {
        LastReadChapterId = chapterId;
        LastReadPosition = position;
        SyncToken = Guid.NewGuid().ToString("N");
        Touch();
    }

    public void SetDownloadMode(DownloadMode mode) { DownloadMode = mode; Touch(); }
}