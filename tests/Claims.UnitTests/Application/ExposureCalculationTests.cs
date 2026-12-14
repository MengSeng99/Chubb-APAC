using Claims.Application.Dashboard;
using Claims.Domain.Claims;
using Claims.Domain.Enums;
using Claims.UnitTests.TestSupport;
using Xunit;

namespace Claims.UnitTests.Application;

/// <summary>
/// Verifies the operational exposure definitions against a real (SQLite) relational store.
/// </summary>
public sealed class ExposureCalculationTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 8, 0, 0, DateTimeKind.Utc);

    private static (Claims.Application.Common.Interfaces.ICurrentUser User, FixedClock Clock) Manager()
    {
        var user = new FakeCurrentUser { Role = UserRole.Manager, Market = null };
        return (user, new FixedClock(Now));
    }

    [Fact]
    public async Task Summary_counts_statuses_and_avoids_double_counting_exposure()
    {
        using var database = new TestDatabase();
        var db = database.Context;
        var claimant = Claims.Domain.Users.User.Create("claimant@test.com", "hash", "Test Claimant", UserRole.Claimant, MarketCode.AU, Now);
        var officer = Claims.Domain.Users.User.Create("officer@test.com", "hash", "Test Officer", UserRole.ClaimsOfficer, MarketCode.AU, Now);
        db.Users.AddRange(claimant, officer);
        await db.SaveChangesAsync();

        var claimantId = claimant.Id;
        Claim BuildForClaimant(string number, ClaimStatus status, decimal estimated, decimal? approved = null, decimal? settled = null, MarketCode market = MarketCode.AU) =>
            Apply(Claim.Create(number, claimantId, market, ClaimType.Motor, Now.AddDays(-2), Now,
                "Incident description used for exposure calculation tests.", "Test location", estimated),
                officer.Id, status, approved, settled);

        static Claim Apply(Claim claim, Guid officerId, ClaimStatus status, decimal? approved, decimal? settled)
        {
            if (status == ClaimStatus.Submitted)
            {
                return claim;
            }

            claim.Assign(officerId, officerId, Now.AddHours(1));

            if (status == ClaimStatus.UnderReview)
            {
                return claim;
            }

            if (status == ClaimStatus.InformationRequired)
            {
                claim.RequestInformation(officerId, "Please supply the repair quote.", Now.AddHours(2));
                return claim;
            }

            var reject = status == ClaimStatus.Rejected;
            claim.RecordAssessment(officerId, "Assessment note for the exposure calculation test.", 0m,
                reject ? AssessmentRecommendation.Reject : AssessmentRecommendation.Approve, "", Now.AddHours(2));

            if (status == ClaimStatus.Assessment)
            {
                return claim;
            }

            claim.RecordDecision(officerId, reject ? DecisionType.Rejected : DecisionType.Approved,
                approved, "Decision recorded for the exposure calculation test.", Now.AddHours(3));

            if (status == ClaimStatus.Settled && settled is not null)
            {
                claim.Settle(officerId, settled.Value, Now.AddHours(4), null, Now.AddHours(4));
            }

            return claim;
        }

        db.Claims.AddRange(
            BuildForClaimant("CLM-AU-2026-00001", ClaimStatus.Submitted, 1_000m),
            BuildForClaimant("CLM-AU-2026-00002", ClaimStatus.UnderReview, 2_000m),
            BuildForClaimant("CLM-AU-2026-00003", ClaimStatus.InformationRequired, 3_000m),
            BuildForClaimant("CLM-AU-2026-00004", ClaimStatus.Assessment, 4_000m),
            BuildForClaimant("CLM-AU-2026-00005", ClaimStatus.Approved, 5_000m, approved: 4_500m),
            BuildForClaimant("CLM-AU-2026-00006", ClaimStatus.Rejected, 6_000m),
            BuildForClaimant("CLM-AU-2026-00007", ClaimStatus.Settled, 7_000m, approved: 6_000m, settled: 5_500m),
            BuildForClaimant("CLM-SG-2026-00001", ClaimStatus.Submitted, 8_000m, market: MarketCode.SG));

        await db.SaveChangesAsync();

        var (user, clock) = Manager();
        var handler = new GetDashboardSummaryQueryHandler(db, user, clock);
        var summary = await handler.Handle(new GetDashboardSummaryQuery(new DashboardFilter()), CancellationToken.None);

        Assert.Equal(8, summary.TotalClaims);
        Assert.Equal(5, summary.ActiveClaims);
        Assert.Equal(1, summary.AwaitingInformation);
        Assert.Equal(1, summary.AwaitingAssessment);
        Assert.Equal(1, summary.ApprovedClaims);
        Assert.Equal(1, summary.RejectedClaims);
        Assert.Equal(1, summary.SettledClaims);

        // Estimated loss counts only claims still in progress; approved claims use the approved amount instead.
        Assert.Equal(1_000m + 2_000m + 3_000m + 4_000m + 8_000m, summary.OutstandingEstimatedExposure);
        Assert.Equal(4_500m, summary.ApprovedButUnsettledExposure);
        Assert.Equal(5_500m, summary.SettledAmount);
    }

    [Fact]
    public async Task Summary_honours_market_filter()
    {
        using var database = new TestDatabase();
        var db = database.Context;
        var claimant = Claims.Domain.Users.User.Create("claimant@test.com", "hash", "Test Claimant", UserRole.Claimant, MarketCode.AU, Now);
        db.Users.Add(claimant);
        await db.SaveChangesAsync();

        db.Claims.AddRange(
            Claim.Create("CLM-AU-2026-00011", claimant.Id, MarketCode.AU, ClaimType.Motor, Now.AddDays(-1), Now,
                "AU claim used to test the market filter.", "Sydney", 1_000m),
            Claim.Create("CLM-SG-2026-00011", claimant.Id, MarketCode.SG, ClaimType.Property, Now.AddDays(-1), Now,
                "SG claim used to test the market filter.", "Singapore", 2_000m));
        await db.SaveChangesAsync();

        var (user, clock) = Manager();
        var handler = new GetDashboardSummaryQueryHandler(db, user, clock);
        var summary = await handler.Handle(
            new GetDashboardSummaryQuery(new DashboardFilter(MarketCode.SG)), CancellationToken.None);

        Assert.Equal(1, summary.TotalClaims);
        Assert.Equal(2_000m, summary.OutstandingEstimatedExposure);
    }

    [Fact]
    public async Task Claims_by_status_returns_every_status_including_zero_rows()
    {
        using var database = new TestDatabase();
        var db = database.Context;
        var claimant = Claims.Domain.Users.User.Create("claimant@test.com", "hash", "Test Claimant", UserRole.Claimant, MarketCode.AU, Now);
        db.Users.Add(claimant);
        await db.SaveChangesAsync();

        db.Claims.Add(Claim.Create("CLM-AU-2026-00021", claimant.Id, MarketCode.AU, ClaimType.Motor, Now.AddDays(-1), Now,
            "Single claim used for the status distribution test.", "Sydney", 1_500m));
        await db.SaveChangesAsync();

        var (user, _) = Manager();
        var handler = new GetClaimsByStatusQueryHandler(db, user);
        var rows = await handler.Handle(new GetClaimsByStatusQuery(new DashboardFilter()), CancellationToken.None);

        Assert.Equal(7, rows.Count);
        Assert.Equal(1, rows.Single(r => r.Status == ClaimStatus.Submitted).Count);
        Assert.Equal(0, rows.Single(r => r.Status == ClaimStatus.Settled).Count);
    }

    [Fact]
    public async Task Claimants_cannot_read_management_reporting()
    {
        using var database = new TestDatabase();
        var claimantUser = new FakeCurrentUser { Role = UserRole.Claimant, Market = MarketCode.AU };
        var handler = new GetDashboardSummaryQueryHandler(database.Context, claimantUser, new FixedClock(Now));

        await Assert.ThrowsAsync<Claims.Application.Common.Exceptions.ForbiddenException>(() =>
            handler.Handle(new GetDashboardSummaryQuery(new DashboardFilter()), CancellationToken.None));
    }
}
