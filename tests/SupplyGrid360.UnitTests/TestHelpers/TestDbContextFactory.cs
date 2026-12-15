using Microsoft.EntityFrameworkCore;
using SupplyGrid360.Application.Abstractions;
using SupplyGrid360.Infrastructure.Persistence;

namespace SupplyGrid360.UnitTests.TestHelpers;

public sealed class FixedDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow { get; set; } = new(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);
}

public sealed class ConcurrencyThrowingDbContext : AppDbContext
{
    public bool ThrowConcurrencyOnSave { get; set; }

    public ConcurrencyThrowingDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (ThrowConcurrencyOnSave)
        {
            throw new DbUpdateConcurrencyException("Simulated optimistic concurrency conflict.");
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}

public static class TestDbContextFactory
{
    public static ConcurrencyThrowingDbContext Create(string? databaseName = null)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString("N"))
            .Options;

        return new ConcurrencyThrowingDbContext(options);
    }
}
