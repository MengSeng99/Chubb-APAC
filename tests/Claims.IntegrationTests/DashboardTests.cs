using Claims.Application.Dashboard;
using Claims.Domain.Enums;
using Xunit;

namespace Claims.IntegrationTests;

public sealed class DashboardTests : ApiTestBase
{
    public DashboardTests(ClaimsApiFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Manager_summary_reports_the_seeded_portfolio()
    {
        var manager = await AsUserAsync("manager.apac@chubb-demo.com");

        var summary = await ReadAsync<DashboardSummaryDto>(await manager.GetAsync("/api/dashboard/summary"));

        Assert.Equal(14, summary.TotalClaims);
        Assert.Equal(10, summary.ActiveClaims);
        Assert.Equal(2, summary.AwaitingInformation);
        Assert.Equal(2, summary.AwaitingAssessment);
        Assert.Equal(1, summary.ApprovedClaims);
        Assert.Equal(1, summary.RejectedClaims);
        Assert.Equal(2, summary.SettledClaims);
        Assert.Equal(228_000m, summary.OutstandingEstimatedExposure);
        Assert.Equal(48_000m, summary.ApprovedButUnsettledExposure);
        Assert.Equal(40_500m, summary.SettledAmount);
    }

    [Fact]
    public async Task Market_filter_narrows_the_summary()
    {
        var manager = await AsUserAsync("manager.apac@chubb-demo.com");

        var summary = await ReadAsync<DashboardSummaryDto>(
            await manager.GetAsync("/api/dashboard/summary?market=SG"));

        Assert.Equal(3, summary.TotalClaims);
        Assert.Equal(3, summary.ActiveClaims);
        Assert.Equal(1, summary.AwaitingInformation);
        Assert.Equal(1, summary.AwaitingAssessment);
        Assert.Equal(88_000m, summary.OutstandingEstimatedExposure);
    }

    [Fact]
    public async Task Officer_summary_is_limited_to_own_market()
    {
        var officer = await AsUserAsync("officer.au@chubb-demo.com");

        var summary = await ReadAsync<DashboardSummaryDto>(await officer.GetAsync("/api/dashboard/summary"));

        Assert.Equal(3, summary.TotalClaims);
        Assert.Equal(2, summary.ActiveClaims);
        Assert.Equal(1, summary.SettledClaims);
    }

    [Fact]
    public async Task Claims_by_status_returns_all_seven_statuses()
    {
        var manager = await AsUserAsync("manager.apac@chubb-demo.com");

        var rows = await ReadAsync<List<ClaimsByStatusDto>>(
            await manager.GetAsync("/api/dashboard/claims-by-status"));

        Assert.Equal(7, rows.Count);
        Assert.Equal(4, rows.Single(r => r.Status == ClaimStatus.Submitted).Count);
        Assert.Equal(2, rows.Single(r => r.Status == ClaimStatus.Settled).Count);
    }

    [Fact]
    public async Task Workload_lists_the_six_market_officers()
    {
        var manager = await AsUserAsync("manager.apac@chubb-demo.com");

        var workload = await ReadAsync<List<OfficerWorkloadDto>>(
            await manager.GetAsync("/api/dashboard/workload"));

        Assert.Equal(6, workload.Count);
        Assert.Contains(workload, o => o.OfficerName == "Priya Nair" && o.ActiveClaims == 1 && o.SettledClaims == 1);
    }

    [Fact]
    public async Task Exposure_by_market_returns_six_markets()
    {
        var manager = await AsUserAsync("manager.apac@chubb-demo.com");

        var markets = await ReadAsync<List<MarketExposureDto>>(
            await manager.GetAsync("/api/dashboard/exposure-by-market"));

        Assert.Equal(6, markets.Count);
        var australia = markets.Single(m => m.Market == MarketCode.AU);
        Assert.Equal(2, australia.ActiveClaims);
        Assert.Equal(50_500m, australia.OutstandingEstimatedExposure);
        Assert.Equal(11_000m, australia.SettledAmount);
    }

    [Fact]
    public async Task Claim_list_supports_status_filter_status_sort_and_paging()
    {
        var manager = await AsUserAsync("manager.apac@chubb-demo.com");

        var submitted = await ReadAsync<PagedClaims>(
            await manager.GetAsync("/api/claims?status=Submitted&sortBy=claimNumber&sortDirection=asc&pageSize=2&page=1"));

        Assert.Equal(4, submitted.TotalCount);
        Assert.Equal(2, submitted.Items.Count);
        Assert.All(submitted.Items, claim => Assert.Equal(ClaimStatus.Submitted, claim.Status));
        Assert.True(string.CompareOrdinal(submitted.Items[0].ClaimNumber, submitted.Items[1].ClaimNumber) < 0);
    }

    private sealed record PagedClaims(
        IReadOnlyList<Claims.Application.Claims.Dtos.ClaimSummaryDto> Items,
        int Page,
        int PageSize,
        int TotalCount);
}
