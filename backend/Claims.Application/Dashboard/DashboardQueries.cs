using Claims.Application.Common.Exceptions;
using Claims.Application.Common.Interfaces;
using Claims.Domain.Claims;
using Claims.Domain.Enums;
using Claims.Domain.Events;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Claims.Application.Dashboard;

// Operational indicators for management. These are descriptive counts of live claim data,
// not actuarial reserves: no incurred-but-not-reported estimate, no discounting, no IBNR.

public sealed record GetDashboardSummaryQuery(DashboardFilter Filter) : IRequest<DashboardSummaryDto>;

public sealed class GetDashboardSummaryQueryHandler : IRequestHandler<GetDashboardSummaryQuery, DashboardSummaryDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IDateTimeProvider _clock;

    public GetDashboardSummaryQueryHandler(IApplicationDbContext db, ICurrentUser currentUser, IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<DashboardSummaryDto> Handle(GetDashboardSummaryQuery request, CancellationToken cancellationToken)
    {
        if (!DashboardAccess.IsAllowed(_currentUser))
        {
            throw new ForbiddenException("Only claims officers and managers can view management reporting.");
        }

        var query = DashboardAccess.ApplyScope(_db.Claims.AsNoTracking(), _currentUser, request.Filter);
        var rows = await query
            .Select(c => new { c.Status, c.EstimatedLoss, c.ApprovedAmount, c.SettlementAmount })
            .ToListAsync(cancellationToken);

        var activeRows = rows.Where(r => ClaimStatusRules.IsActive(r.Status)).ToList();
        var approvedRows = rows.Where(r => r.Status == ClaimStatus.Approved).ToList();
        var settledRows = rows.Where(r => r.Status == ClaimStatus.Settled).ToList();

        var processedEvents = await _db.OutboxEvents.AsNoTracking().CountAsync(e => e.ProcessedAtUtc != null, cancellationToken);
        var pendingEvents = await _db.OutboxEvents.AsNoTracking().CountAsync(e => e.ProcessedAtUtc == null, cancellationToken);

        return new DashboardSummaryDto(
            TotalClaims: rows.Count,
            ActiveClaims: activeRows.Count,
            AwaitingInformation: rows.Count(r => r.Status == ClaimStatus.InformationRequired),
            AwaitingAssessment: rows.Count(r => r.Status == ClaimStatus.Assessment),
            ApprovedClaims: approvedRows.Count,
            RejectedClaims: rows.Count(r => r.Status == ClaimStatus.Rejected),
            SettledClaims: settledRows.Count,
            OutstandingEstimatedExposure: activeRows.Sum(r => r.EstimatedLoss),
            ApprovedButUnsettledExposure: approvedRows.Sum(r => r.ApprovedAmount ?? 0m),
            SettledAmount: settledRows.Sum(r => r.SettlementAmount ?? 0m),
            ProcessedEvents: processedEvents,
            PendingEvents: pendingEvents,
            AsOfUtc: _clock.UtcNow);
    }
}

public sealed record GetOfficerWorkloadQuery(DashboardFilter Filter) : IRequest<IReadOnlyList<OfficerWorkloadDto>>;

public sealed class GetOfficerWorkloadQueryHandler : IRequestHandler<GetOfficerWorkloadQuery, IReadOnlyList<OfficerWorkloadDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;

    public GetOfficerWorkloadQueryHandler(IApplicationDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<OfficerWorkloadDto>> Handle(GetOfficerWorkloadQuery request, CancellationToken cancellationToken)
    {
        if (!DashboardAccess.IsAllowed(_currentUser))
        {
            throw new ForbiddenException("Only claims officers and managers can view workload reporting.");
        }

        var officers = await _db.Users.AsNoTracking()
            .Where(u => u.Role == UserRole.ClaimsOfficer && u.IsActive)
            .Where(u => _currentUser.Role == UserRole.Manager || u.Market == _currentUser.Market)
            .Where(u => request.Filter.Market == null || u.Market == request.Filter.Market)
            .Select(u => new { u.Id, u.FullName, u.Market })
            .ToListAsync(cancellationToken);

        var claims = await DashboardAccess
            .ApplyScope(_db.Claims.AsNoTracking(), _currentUser, request.Filter)
            .Where(c => c.AssignedOfficerId != null)
            .Select(c => new { OfficerId = c.AssignedOfficerId!.Value, c.Status, c.EstimatedLoss })
            .ToListAsync(cancellationToken);

        var byOfficer = claims.GroupBy(c => c.OfficerId).ToDictionary(g => g.Key, g => g.ToList());

        return officers.Select(officer =>
        {
            var assigned = byOfficer.TryGetValue(officer.Id, out var list) ? list : [];
            var active = assigned.Where(c => ClaimStatusRules.IsActive(c.Status)).ToList();

            return new OfficerWorkloadDto(
                officer.Id,
                officer.FullName,
                officer.Market,
                active.Count,
                assigned.Count(c => c.Status == ClaimStatus.InformationRequired),
                assigned.Count(c => c.Status == ClaimStatus.Assessment),
                assigned.Count(c => c.Status == ClaimStatus.Approved),
                assigned.Count(c => c.Status == ClaimStatus.Settled),
                assigned.Count,
                active.Sum(c => c.EstimatedLoss));
        }).OrderByDescending(o => o.ActiveClaims).ToList();
    }
}

public sealed record GetClaimsByStatusQuery(DashboardFilter Filter) : IRequest<IReadOnlyList<ClaimsByStatusDto>>;

public sealed class GetClaimsByStatusQueryHandler : IRequestHandler<GetClaimsByStatusQuery, IReadOnlyList<ClaimsByStatusDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;

    public GetClaimsByStatusQueryHandler(IApplicationDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<ClaimsByStatusDto>> Handle(GetClaimsByStatusQuery request, CancellationToken cancellationToken)
    {
        if (!DashboardAccess.IsAllowed(_currentUser))
        {
            throw new ForbiddenException("Only claims officers and managers can view management reporting.");
        }

        var rows = await DashboardAccess
            .ApplyScope(_db.Claims.AsNoTracking(), _currentUser, request.Filter)
            .Select(c => new { c.Status, c.EstimatedLoss, c.ApprovedAmount, c.SettlementAmount })
            .ToListAsync(cancellationToken);

        return Enum.GetValues<ClaimStatus>()
            .Select(status =>
            {
                var group = rows.Where(r => r.Status == status).ToList();
                return new ClaimsByStatusDto(
                    status,
                    group.Count,
                    group.Sum(r => r.EstimatedLoss),
                    group.Sum(r => r.ApprovedAmount ?? 0m),
                    group.Sum(r => r.SettlementAmount ?? 0m));
            })
            .ToList();
    }
}

internal static class DashboardAccess
{
    public static bool IsAllowed(ICurrentUser user) =>
        user.IsAuthenticated && user.Role is UserRole.Manager or UserRole.ClaimsOfficer;

    public static IQueryable<Claim> ApplyScope(
        IQueryable<Claim> query,
        ICurrentUser user,
        DashboardFilter filter)
    {
        // Officers see their own market only; managers see the whole portfolio.
        if (user.Role == UserRole.ClaimsOfficer)
        {
            query = query.Where(c => user.Market != null && c.Market == user.Market);
        }

        if (filter.Market is not null)
        {
            query = query.Where(c => c.Market == filter.Market);
        }

        if (filter.ClaimType is not null)
        {
            query = query.Where(c => c.ClaimType == filter.ClaimType);
        }

        if (filter.CreatedFromUtc is not null)
        {
            query = query.Where(c => c.CreatedAtUtc >= filter.CreatedFromUtc);
        }

        if (filter.CreatedToUtc is not null)
        {
            query = query.Where(c => c.CreatedAtUtc <= filter.CreatedToUtc);
        }

        return query;
    }
}
