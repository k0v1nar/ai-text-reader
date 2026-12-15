using AIBookReader.Domain.Common;

namespace AIBookReader.Domain.Identity;

public class RefreshToken : Entity<Guid>
{
    public Guid UserId { get; private set; }
    public string Token { get; private set; } = default!;
    public DateTime ExpiresAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }

    private RefreshToken() { }

    public static RefreshToken Issue(Guid userId, string token, TimeSpan lifetime) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Token = token,
            ExpiresAt = DateTime.UtcNow.Add(lifetime)
        };

    public void Revoke() { RevokedAt = DateTime.UtcNow; Touch(); }
    public bool IsActive => RevokedAt is null && ExpiresAt > DateTime.UtcNow;
}