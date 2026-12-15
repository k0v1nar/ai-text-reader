using AIBookReader.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AIBookReader.Tests.Helpers;

internal static class TestDb
{
    public static AppDbContext Create()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(opts);
    }

    public static void SetProperty(object obj, string propertyName, object? value)
    {
        var prop = obj.GetType().GetProperty(
            propertyName,
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
            ?? throw new InvalidOperationException(
                $"Property '{propertyName}' not found on {obj.GetType().Name}");
        prop.SetValue(obj, value);
    }
}