using Claims.Application.Claims.Dtos;
using Claims.Application.Common.Interfaces;
using Claims.Application.Common.Models;
using Claims.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Claims.Application.Claims.Queries;

public sealed record GetClaimsQuery(
    int Page = 1,
    int PageSize = 20,
    MarketCode? Market = null,
    ClaimType? ClaimType = null,
    ClaimStatus? Status = null,
    Guid? AssignedOfficerId = null,
    string? Search = null,
    string? SortBy = null,
    string? SortDirection = null) : IRequest<PagedResult<ClaimSummaryDto>>;

public sealed class GetClaimsQueryHandler : IRequestHandler<GetClaimsQuery, PagedResult<ClaimSummaryDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;

    public GetClaimsQueryHandler(IApplicationDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<PagedResult<ClaimSummaryDto>> Handle(GetClaimsQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var query = _db.Claims.AsNoTracking();

        // Row-level scoping is applied on the server from the authenticated identity only.
        query = _currentUser.Role switch
        {
            UserRole.Claimant => query.Where(c => c.ClaimantId == _currentUser.UserId),
            UserRole.ClaimsOfficer => query.Where(c =>
                c.AssignedOfficerId == _currentUser.UserId
                || (_currentUser.Market != null && c.Market == _currentUser.Market)),
            UserRole.Manager => query,
            _ => query.Where(_ => false)
        };

        if (request.Market is not null)
        {
            query = query.Where(c => c.Market == request.Market);
        }

        if (request.ClaimType is not null)
        {
            query = query.Where(c => c.ClaimType == request.ClaimType);
        }

        if (request.Status is not null)
        {
            query = query.Where(c => c.Status == request.Status);
        }

        if (request.AssignedOfficerId is not null)
        {
            query = query.Where(c => c.AssignedOfficerId == request.AssignedOfficerId);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            query = query.Where(c => c.ClaimNumber.Contains(term) || c.Description.Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        query = (request.SortBy?.ToLowerInvariant(), request.SortDirection?.ToLowerInvariant() == "asc") switch
        {
            ("estimatedloss", true) => query.OrderBy(c => c.EstimatedLoss),
            ("estimatedloss", false) => query.OrderByDescending(c => c.EstimatedLoss),
            ("claimnumber", true) => query.OrderBy(c => c.ClaimNumber),
            ("claimnumber", false) => query.OrderByDescending(c => c.ClaimNumber),
            ("status", true) => query.OrderBy(c => c.Status),
            ("status", false) => query.OrderByDescending(c => c.Status),
            ("updatedat", true) => query.OrderBy(c => c.UpdatedAtUtc),
            ("updatedat", false) => query.OrderByDescending(c => c.UpdatedAtUtc),
            (_, true) => query.OrderBy(c => c.CreatedAtUtc),
            _ => query.OrderByDescending(c => c.CreatedAtUtc)
        };

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var names = await ClaimLoader.GetNamesAsync(
            _db,
            items.Select(c => c.ClaimantId).Concat(items.Where(c => c.AssignedOfficerId != null).Select(c => c.AssignedOfficerId!.Value)),
            cancellationToken);

        return new PagedResult<ClaimSummaryDto>
        {
            Items = items.Select(c => ClaimMapping.ToSummary(c, names)).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }
}
