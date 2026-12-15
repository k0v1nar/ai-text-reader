using AIBookReader.Domain.Common;

namespace AIBookReader.Domain.Library;

public class ReadingProgress : Entity<Guid>
{
    public Guid UserId { get; private set; }
    public Guid ChapterId { get; private set; }
    public int Position { get; private set; }
    public bool IsRead { get; private set; }

    private ReadingProgress() { }

    public static ReadingProgress Create(Guid userId, Guid chapterId) =>
        new() { Id = Guid.NewGuid(), UserId = userId, ChapterId = chapterId };

    public void Update(int position, bool isRead)
    {
        Position = position;
        IsRead = isRead;
        Touch();
    }
}