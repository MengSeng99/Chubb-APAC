using Claims.Application.Common.Security;
using Claims.Application.Common.Interfaces;
using Claims.Domain.Claims;
using Claims.Domain.Enums;
using Claims.UnitTests.TestSupport;
using Xunit;

namespace Claims.UnitTests.Domain;

public sealed class ClaimAccessRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 8, 0, 0, DateTimeKind.Utc);
    private static readonly Guid ClaimantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OtherClaimantId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid OfficerId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private static Claim NewClaim() => Claim.Create(
        "CLM-AU-2026-00010", ClaimantId, MarketCode.AU, ClaimType.Property,
        Now.AddDays(-1), Now, "Water damage to the ceiling and floorboards.", "Melbourne VIC", 8000m);

    private static FakeCurrentUser Claimant(Guid id) => new() { UserId = id, Role = UserRole.Claimant, Market = MarketCode.AU };
    private static FakeCurrentUser Officer(Guid id, MarketCode market) => new() { UserId = id, Role = UserRole.ClaimsOfficer, Market = market };
    private static FakeCurrentUser Manager() => new() { UserId = Guid.NewGuid(), Role = UserRole.Manager, Market = null };

    [Fact]
    public void Claimant_can_view_only_their_own_claim()
    {
        var claim = NewClaim();

        Assert.True(ClaimAccessRules.CanView(claim, Claimant(ClaimantId)));
        Assert.False(ClaimAccessRules.CanView(claim, Claimant(OtherClaimantId)));
    }

    [Fact]
    public void Officer_can_view_claims_in_their_market_but_not_other_markets()
    {
        var claim = NewClaim();

        Assert.True(ClaimAccessRules.CanView(claim, Officer(OfficerId, MarketCode.AU)));
        Assert.False(ClaimAccessRules.CanView(claim, Officer(OfficerId, MarketCode.SG)));
    }

    [Fact]
    public void Officer_can_view_a_claim_assigned_to_them_outside_their_market()
    {
        var claim = NewClaim();
        claim.Assign(OfficerId, Guid.NewGuid(), Now.AddHours(1));

        Assert.True(ClaimAccessRules.CanView(claim, Officer(OfficerId, MarketCode.SG)));
    }

    [Fact]
    public void Manager_can_view_all_claims_and_anonymous_cannot()
    {
        var claim = NewClaim();

        Assert.True(ClaimAccessRules.CanView(claim, Manager()));
        Assert.False(ClaimAccessRules.CanView(claim, new FakeCurrentUser { IsAuthenticated = false }));
    }

    [Fact]
    public void Officer_may_only_assign_to_themselves_within_market()
    {
        var claim = NewClaim();
        var auOfficer = Officer(OfficerId, MarketCode.AU);
        var sgOfficer = Officer(OfficerId, MarketCode.SG);

        Assert.True(ClaimAccessRules.CanAssign(claim, auOfficer, OfficerId));
        Assert.False(ClaimAccessRules.CanAssign(claim, sgOfficer, OfficerId));
        Assert.False(ClaimAccessRules.CanAssign(claim, auOfficer, Guid.NewGuid()));
        Assert.True(ClaimAccessRules.CanAssign(claim, Manager(), Guid.NewGuid()));
    }

    [Fact]
    public void Workflow_actions_belong_to_the_assigned_officer_or_manager()
    {
        var claim = NewClaim();
        var assigned = Officer(OfficerId, MarketCode.AU);
        var colleague = Officer(Guid.NewGuid(), MarketCode.AU);

        Assert.False(ClaimAccessRules.CanManageWorkflow(claim, assigned));

        claim.Assign(OfficerId, Guid.NewGuid(), Now.AddHours(1));

        Assert.True(ClaimAccessRules.CanManageWorkflow(claim, assigned));
        Assert.False(ClaimAccessRules.CanManageWorkflow(claim, colleague));
        Assert.False(ClaimAccessRules.CanManageWorkflow(claim, Claimant(ClaimantId)));
        Assert.True(ClaimAccessRules.CanManageWorkflow(claim, Manager()));
    }

    [Fact]
    public void Only_the_owning_claimant_can_respond_to_information_requests()
    {
        var claim = NewClaim();

        Assert.True(ClaimAccessRules.CanRespondToInformation(claim, Claimant(ClaimantId)));
        Assert.False(ClaimAccessRules.CanRespondToInformation(claim, Claimant(OtherClaimantId)));
        Assert.False(ClaimAccessRules.CanRespondToInformation(claim, Manager()));
    }

    [Fact]
    public void Actions_are_limited_by_status()
    {
        var claim = NewClaim();
        claim.Assign(OfficerId, Guid.NewGuid(), Now.AddHours(1));
        var officer = Officer(OfficerId, MarketCode.AU);

        var actions = ClaimActionPolicy.AllowedActions(claim, officer);

        Assert.Contains("request-information", actions);
        Assert.Contains("assessment", actions);
        Assert.DoesNotContain("decision", actions);
        Assert.DoesNotContain("settlement", actions);
    }
}
