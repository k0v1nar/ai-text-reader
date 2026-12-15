using AIBookReader.Domain;
using AIBookReader.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace AIBookReader.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(AppDbContext db, CancellationToken ct = default)
    {
        if (await db.Users.AnyAsync(ct)) return;

        var admin = User.Create("admin", BCrypt.Net.BCrypt.HashPassword("admin123!"), UserRole.Admin);
        var reader = User.Create("reader", BCrypt.Net.BCrypt.HashPassword("reader123!"), UserRole.Reader);

        db.Users.AddRange(admin, reader);
        await db.SaveChangesAsync(ct);
    }
}