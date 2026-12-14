using Claims.Application.Common.Interfaces;
using Claims.Domain.Enums;
using Claims.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Claims.UnitTests.TestSupport;

/// <summary>SQLite in-memory database so query handlers run against a real relational provider.</summary>
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ClaimsDbContext _context;

    public TestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ClaimsDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new ClaimsDbContext(options);
        _context.Database.EnsureCreated();
    }

    public ClaimsDbContext Context => _context;

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}

public sealed class FixedClock : IDateTimeProvider
{
    public FixedClock(DateTime nowUtc) => UtcNow = nowUtc;

    public DateTime UtcNow { get; }
}

public sealed class FakeCurrentUser : ICurrentUser
{
    public Guid UserId { get; init; } = Guid.NewGuid();
    public string Email { get; init; } = "test@chubb-demo.com";
    public UserRole Role { get; init; } = UserRole.Claimant;
    public MarketCode? Market { get; init; } = MarketCode.AU;
    public bool IsAuthenticated { get; init; } = true;
}
