using System.Net;
using System.Net.Http.Json;
using Claims.Application.Claims.Dtos;
using Xunit;

namespace Claims.IntegrationTests;

public sealed class AuthorizationTests : ApiTestBase
{
    public AuthorizationTests(ClaimsApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Claimant_cannot_open_a_claim_owned_by_another_claimant()
    {
        var manager = await AsUserAsync("manager.apac@chubb-demo.com");
        var sgClaim = await FindClaimAsync(manager, $"CLM-SG-{DateTime.UtcNow.Year}-00001");

        var claimant = await AsUserAsync("claimant.au@chubb-demo.com");
        var response = await claimant.GetAsync($"/api/claims/{sgClaim.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Officer_cannot_open_a_claim_from_another_market()
    {
        var manager = await AsUserAsync("manager.apac@chubb-demo.com");
        var hkClaim = await FindClaimAsync(manager, $"CLM-HK-{DateTime.UtcNow.Year}-00001");

        var officer = await AsUserAsync("officer.au@chubb-demo.com");
        var response = await officer.GetAsync($"/api/claims/{hkClaim.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Officer_sees_only_own_market_in_the_claim_list()
    {
        var officer = await AsUserAsync("officer.au@chubb-demo.com");

        var page = await ReadAsync<PagedClaims>(await officer.GetAsync("/api/claims?pageSize=100"));

        Assert.NotEmpty(page.Items);
        Assert.All(page.Items, claim => Assert.Equal("AU", claim.Market.ToString()));
    }

    [Fact]
    public async Task Claimant_cannot_use_the_assignment_endpoint()
    {
        var claimant = await AsUserAsync("claimant.au@chubb-demo.com");
        var claim = await FindClaimAsync(claimant, $"CLM-AU-{DateTime.UtcNow.Year}-00001");
        var me = await ReadAsync<UserDto>(await claimant.GetAsync("/api/auth/me"));

        var response = await claimant.PostAsJsonAsync(
            $"/api/claims/{claim.Id}/assign",
            new { officerId = me.Id });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Officer_cannot_assign_a_claim_to_another_officer()
    {
        var officer = await AsUserAsync("officer.au@chubb-demo.com");
        var claim = await FindClaimAsync(officer, $"CLM-AU-{DateTime.UtcNow.Year}-00001");

        // The SG officer exists, but the caller is not allowed to hand work to a colleague.
        var manager = await AsUserAsync("manager.apac@chubb-demo.com");
        var sgClaim = await FindClaimAsync(manager, $"CLM-SG-{DateTime.UtcNow.Year}-00003");
        var sgOfficer = await ReadAsync<ClaimDetailDto>(await manager.GetAsync($"/api/claims/{sgClaim.Id}"));

        var response = await officer.PostAsJsonAsync(
            $"/api/claims/{claim.Id}/assign",
            new { officerId = sgOfficer.AssignedOfficerId ?? Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Claimant_cannot_open_management_reporting()
    {
        var claimant = await AsUserAsync("claimant.au@chubb-demo.com");

        var response = await claimant.GetAsync("/api/dashboard/summary");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Officer_from_another_market_cannot_settle_a_claim()
    {
        var manager = await AsUserAsync("manager.apac@chubb-demo.com");
        var approved = await FindClaimAsync(manager, $"CLM-HK-{DateTime.UtcNow.Year}-00002");
        var officer = await AsUserAsync("officer.au@chubb-demo.com");

        var response = await officer.PostAsJsonAsync(
            $"/api/claims/{approved.Id}/settlement",
            new { settlementAmount = 48000m, settlementDate = DateTime.UtcNow.AddDays(-1), remarks = "Attempt from another market." });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Manager_workflow_action_on_unknown_claim_returns_404()
    {
        var manager = await AsUserAsync("manager.apac@chubb-demo.com");

        var response = await manager.PostAsJsonAsync(
            $"/api/claims/{Guid.NewGuid()}/assign",
            new { officerId = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private sealed record PagedClaims(
        IReadOnlyList<ClaimSummaryDto> Items,
        int Page,
        int PageSize,
        int TotalCount);
}
