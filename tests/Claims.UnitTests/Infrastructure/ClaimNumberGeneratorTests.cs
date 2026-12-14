using Claims.Domain.Claims;
using Claims.Domain.Enums;
using Claims.Domain.Users;
using Claims.Infrastructure.Persistence;
using Claims.UnitTests.TestSupport;
using Xunit;

namespace Claims.UnitTests.Infrastructure;

public sealed class ClaimNumberGeneratorTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Generates_first_number_for_market_and_year()
    {
        using var database = new TestDatabase();
        var generator = new ClaimNumberGenerator(database.Context, new FixedClock(Now));

        var number = await generator.NextAsync(MarketCode.AU, CancellationToken.None);

        Assert.Equal("CLM-AU-2026-00001", number);
    }

    [Fact]
    public async Task Generates_next_sequence_after_existing_claim()
    {
        using var database = new TestDatabase();
        var db = database.Context;
        var claimant = User.Create("claimant@test.com", "hash", "Test Claimant", UserRole.Claimant, MarketCode.AU, Now);
        db.Users.Add(claimant);
        await db.SaveChangesAsync();

        db.Claims.Add(Claim.Create("CLM-AU-2026-00007", claimant.Id, MarketCode.AU, ClaimType.Motor, Now.AddDays(-1), Now,
            "Existing claim used to test claim number sequencing.", "Sydney", 1000m));
        await db.SaveChangesAsync();

        var generator = new ClaimNumberGenerator(db, new FixedClock(Now));

        Assert.Equal("CLM-AU-2026-00008", await generator.NextAsync(MarketCode.AU, CancellationToken.None));
    }

    [Fact]
    public async Task Sequence_is_independent_per_market()
    {
        using var database = new TestDatabase();
        var db = database.Context;
        var claimant = User.Create("claimant@test.com", "hash", "Test Claimant", UserRole.Claimant, MarketCode.AU, Now);
        db.Users.Add(claimant);
        await db.SaveChangesAsync();

        db.Claims.Add(Claim.Create("CLM-AU-2026-00003", claimant.Id, MarketCode.AU, ClaimType.Motor, Now.AddDays(-1), Now,
            "AU claim used to test per-market sequencing.", "Sydney", 1000m));
        await db.SaveChangesAsync();

        var generator = new ClaimNumberGenerator(db, new FixedClock(Now));

        Assert.Equal("CLM-AU-2026-00004", await generator.NextAsync(MarketCode.AU, CancellationToken.None));
        Assert.Equal("CLM-SG-2026-00001", await generator.NextAsync(MarketCode.SG, CancellationToken.None));
    }

    [Fact]
    public async Task Claim_numbers_are_unique_per_year()
    {
        using var database = new TestDatabase();
        var db = database.Context;
        var generator = new ClaimNumberGenerator(db, new FixedClock(Now));

        var first = await generator.NextAsync(MarketCode.MY, CancellationToken.None);
        var claimant = User.Create("claimant@test.com", "hash", "Test Claimant", UserRole.Claimant, MarketCode.MY, Now);
        db.Users.Add(claimant);
        await db.SaveChangesAsync();

        db.Claims.Add(Claim.Create(first, claimant.Id, MarketCode.MY, ClaimType.Property, Now.AddDays(-1), Now,
            "Claim used to test generated number uniqueness.", "Kuala Lumpur", 1000m));
        await db.SaveChangesAsync();

        var second = await generator.NextAsync(MarketCode.MY, CancellationToken.None);

        Assert.Equal("CLM-MY-2026-00001", first);
        Assert.Equal("CLM-MY-2026-00002", second);
    }
}
