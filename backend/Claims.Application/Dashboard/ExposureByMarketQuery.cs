using Claims.Application.Common.Exceptions;
using Claims.Application.Common.Interfaces;
using Claims.Domain.Claims;
using Claims.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Claims.Application.Dashboard;

public sealed record MarketExposureDto(
    MarketCode Market,
    int TotalClaims,
    int ActiveClaims,
    decimal OutstandingEstimatedExposure,
    decimal ApprovedButUnsettledExposure,
    decimal SettledAmount);

public sealed record GetExposureByMarketQuery(DashboardFilter Filter) : IRequest<IReadOnlyList<MarketExposureDto>>;

public sealed class GetExposureByMarketQueryHandler
    : IRequestHandler<GetExposureByMarketQuery, IReadOnlyList<MarketExposureDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;

    public GetExposureByMarketQueryHandler(IApplicationDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<MarketExposureDto>> Handle(
        GetExposureByMarketQuery request,
        CancellationToken cancellationToken)
    {
        if (!DashboardAccess.IsAllowed(_currentUser))
        {
            throw new ForbiddenException("Only claims officers and managers can view exposure reporting.");
        }

        var rows = await DashboardAccess
            .ApplyScope(_db.Claims.AsNoTracking(), _currentUser, request.Filter)
            .Select(c => new { c.Market, c.Status, c.EstimatedLoss, c.ApprovedAmount, c.SettlementAmount })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(r => r.Market)
            .OrderBy(g => g.Key.ToString())
            .Select(group =>
            {
                var active = group.Where(r => ClaimStatusRules.IsActive(r.Status)).ToList();
                var approved = group.Where(r => r.Status == ClaimStatus.Approved).ToList();
                var settled = group.Where(r => r.Status == ClaimStatus.Settled).ToList();

                return new MarketExposureDto(
                    group.Key,
                    group.Count(),
                    active.Count,
                    active.Sum(r => r.EstimatedLoss),
                    approved.Sum(r => r.ApprovedAmount ?? 0m),
                    settled.Sum(r => r.SettlementAmount ?? 0m));
            })
            .ToList();
    }
}
