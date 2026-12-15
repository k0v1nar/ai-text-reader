using AIBookReader.Domain.Common;

namespace AIBookReader.Domain.Identity;

public class User : AggregateRoot<Guid>
{
    public string Username { get; private set; } = default!;
    public string PasswordHash { get; private set; } = default!;
    public UserRole Role { get; private set; }
    public DateTime? LastLoginAt { get; private set; }

    private User() { }

    public static User Create(string username, string passwordHash, UserRole role) =>
        new()
        {
            Id = Guid.NewGuid(),
            Username = username,
            PasswordHash = passwordHash,
            Role = role
        };

    public void ChangePassword(string passwordHash)
    {
        PasswordHash = passwordHash;
        Touch();
    }

    public void ChangeUsername(string username)
    {
        Username = username;
        Touch();
    }

    public void RegisterLogin() { LastLoginAt = DateTime.UtcNow; Touch(); }
    public void ChangeRole(UserRole role) { Role = role; Touch(); }
}