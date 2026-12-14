using Claims.Application.Common.Exceptions;
using Claims.Application.Common.Interfaces;
using Claims.Domain.Claims;
using Microsoft.EntityFrameworkCore;

namespace Claims.Application.Claims;

internal static class ClaimLoader
{
    public static IQueryable<Claim> WithAllDetails(this IQueryable<Claim> query) => query
        .Include(c => c.StatusHistory)
        .Include(c => c.Documents)
        .Include(c => c.Assignments)
        .Include(c => c.Assessments)
        .Include(c => c.Decisions)
        .Include(c => c.InformationRequests);

    public static async Task<Claim> LoadForUpdateAsync(
        IApplicationDbContext db,
        Guid claimId,
        CancellationToken cancellationToken)
    {
        var claim = await db.Claims
            .WithAllDetails()
            .FirstOrDefaultAsync(c => c.Id == claimId, cancellationToken);

        return claim ?? throw new NotFoundException($"Claim {claimId} was not found.");
    }

    public static async Task<Dictionary<Guid, string>> GetNamesAsync(
        IApplicationDbContext db,
        IEnumerable<Guid> userIds,
        CancellationToken cancellationToken)
    {
        var ids = userIds.Where(id => id != Guid.Empty).Distinct().ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        return await db.Users
            .AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName, cancellationToken);
    }

    public static async Task<Dictionary<Guid, string>> GetNamesForClaimAsync(
        IApplicationDbContext db,
        Claim claim,
        CancellationToken cancellationToken)
    {
        var ids = new List<Guid> { claim.ClaimantId };
        if (claim.AssignedOfficerId is not null)
        {
            ids.Add(claim.AssignedOfficerId.Value);
        }

        ids.AddRange(claim.StatusHistory.Select(h => h.ChangedById));
        ids.AddRange(claim.Documents.Select(d => d.UploadedById));
        ids.AddRange(claim.Assessments.Select(a => a.OfficerId));
        ids.AddRange(claim.Decisions.Select(d => d.OfficerId));
        ids.AddRange(claim.InformationRequests.Select(r => r.RequestedById));

        return await GetNamesAsync(db, ids, cancellationToken);
    }
}
