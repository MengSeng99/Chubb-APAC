using Claims.Application.Common.Interfaces;
using Claims.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Claims.Infrastructure.Persistence;

/// <summary>
/// Generates CLM-{market}-{year}-{seq} claim numbers. The Claims.ClaimNumber unique index
/// is the final guarantee; a duplicate insert is reported as a conflict.
/// </summary>
public sealed class ClaimNumberGenerator : IClaimNumberGenerator
{
    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public ClaimNumberGenerator(IApplicationDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<string> NextAsync(MarketCode market, CancellationToken cancellationToken)
    {
        var year = _clock.UtcNow.Year;
        var prefix = $"CLM-{market}-{year}-";

        var existing = await _db.Claims
            .AsNoTracking()
            .Where(c => c.ClaimNumber.StartsWith(prefix))
            .Select(c => c.ClaimNumber)
            .ToListAsync(cancellationToken);

        var highest = existing
            .Select(number => int.TryParse(number[prefix.Length..], out var value) ? value : 0)
            .DefaultIfEmpty(0)
            .Max();

        return $"{prefix}{highest + 1:D5}";
    }
}
