using Claims.Domain.Claims;
using Claims.Domain.Enums;
using Claims.Domain.Events;
using Claims.Domain.Notifications;
using Claims.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Claims.Application.Common.Interfaces;

/// <summary>
/// Persistence facade used by the application layer. Kept intentionally small:
/// EF Core unit of work plus query roots. No generic repository.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<Claim> Claims { get; }
    DbSet<OutboxEvent> OutboxEvents { get; }
    DbSet<Notification> Notifications { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>Identity of the caller, derived only from the validated JWT.</summary>
public interface ICurrentUser
{
    Guid UserId { get; }
    string Email { get; }
    UserRole Role { get; }
    MarketCode? Market { get; }
    bool IsAuthenticated { get; }
}

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string passwordHash, string password);
}

public sealed record AuthTokenResult(string Token, DateTime ExpiresAtUtc);

public interface ITokenService
{
    AuthTokenResult CreateToken(User user);
}

public interface IClaimNumberGenerator
{
    Task<string> NextAsync(MarketCode market, CancellationToken cancellationToken);
}

/// <summary>Local file storage abstraction. Production could swap this for object storage.</summary>
public interface IFileStorage
{
    Task<string> SaveAsync(Guid claimId, string fileName, Stream content, CancellationToken cancellationToken);
    Stream OpenRead(string storagePath);
    bool Exists(string storagePath);
}
