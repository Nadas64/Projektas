using backend.Data;
using Microsoft.EntityFrameworkCore;

namespace Backend.Tests.Repositories;

/// <summary>
/// A separate in-memory database for each instance. Seed and query through different contexts,
/// so related entities are only loaded when the repository includes them.
/// </summary>
internal sealed class InMemoryDatabase
{
    private readonly DbContextOptions<AppDbContext> _options = new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase($"repository-tests-{Guid.NewGuid():N}")
        .Options;

    public AppDbContext CreateContext() => new(_options);

    public async Task SeedAsync(params object[] entities)
    {
        await using var db = CreateContext();
        db.AddRange(entities);
        await db.SaveChangesAsync();
    }
}
