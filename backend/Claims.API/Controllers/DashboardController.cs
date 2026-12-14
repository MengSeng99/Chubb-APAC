using Claims.Application.Dashboard;
using Claims.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Claims.API.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Roles = $"{nameof(UserRole.ClaimsOfficer)},{nameof(UserRole.Manager)}")]
public sealed class DashboardController : ControllerBase
{
    private readonly ISender _sender;

    public DashboardController(ISender sender) => _sender = sender;

    /// <summary>Operational claim counts and exposures. Not an actuarial reserve calculation.</summary>
    [HttpGet("summary")]
    [ProducesResponseType(typeof(DashboardSummaryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardSummaryDto>> Summary(
        [FromQuery] MarketCode? market = null,
        [FromQuery] ClaimType? claimType = null,
        [FromQuery] DateTime? createdFrom = null,
        [FromQuery] DateTime? createdTo = null,
        CancellationToken cancellationToken = default) =>
        Ok(await _sender.Send(
            new GetDashboardSummaryQuery(BuildFilter(market, claimType, createdFrom, createdTo)),
            cancellationToken));

    [HttpGet("workload")]
    [ProducesResponseType(typeof(IReadOnlyList<OfficerWorkloadDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OfficerWorkloadDto>>> Workload(
        [FromQuery] MarketCode? market = null,
        [FromQuery] ClaimType? claimType = null,
        [FromQuery] DateTime? createdFrom = null,
        [FromQuery] DateTime? createdTo = null,
        CancellationToken cancellationToken = default) =>
        Ok(await _sender.Send(
            new GetOfficerWorkloadQuery(BuildFilter(market, claimType, createdFrom, createdTo)),
            cancellationToken));

    [HttpGet("claims-by-status")]
    [ProducesResponseType(typeof(IReadOnlyList<ClaimsByStatusDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ClaimsByStatusDto>>> ClaimsByStatus(
        [FromQuery] MarketCode? market = null,
        [FromQuery] ClaimType? claimType = null,
        [FromQuery] DateTime? createdFrom = null,
        [FromQuery] DateTime? createdTo = null,
        CancellationToken cancellationToken = default) =>
        Ok(await _sender.Send(
            new GetClaimsByStatusQuery(BuildFilter(market, claimType, createdFrom, createdTo)),
            cancellationToken));

    /// <summary>Outstanding and settled amounts per APAC market.</summary>
    [HttpGet("exposure-by-market")]
    [ProducesResponseType(typeof(IReadOnlyList<MarketExposureDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MarketExposureDto>>> ExposureByMarket(
        [FromQuery] MarketCode? market = null,
        [FromQuery] ClaimType? claimType = null,
        [FromQuery] DateTime? createdFrom = null,
        [FromQuery] DateTime? createdTo = null,
        CancellationToken cancellationToken = default) =>
        Ok(await _sender.Send(
            new GetExposureByMarketQuery(BuildFilter(market, claimType, createdFrom, createdTo)),
            cancellationToken));

    private static DashboardFilter BuildFilter(
        MarketCode? market,
        ClaimType? claimType,
        DateTime? createdFrom,
        DateTime? createdTo) =>
        new(market, claimType, AsUtc(createdFrom), AsUtc(createdTo));

    private static DateTime? AsUtc(DateTime? value) => value switch
    {
        null => null,
        { Kind: DateTimeKind.Utc } => value,
        _ => DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
    };
}
