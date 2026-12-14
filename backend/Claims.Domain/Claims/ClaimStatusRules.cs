using Claims.Domain.Enums;

namespace Claims.Domain.Claims;

/// <summary>
/// The single source of truth for the claims lifecycle:
/// Submitted -> UnderReview -> InformationRequired -> UnderReview -> Assessment
/// -> Approved/Rejected -> Settled.
/// </summary>
public static class ClaimStatusRules
{
    private static readonly IReadOnlyDictionary<ClaimStatus, ClaimStatus[]> Allowed =
        new Dictionary<ClaimStatus, ClaimStatus[]>
        {
            [ClaimStatus.Submitted] = [ClaimStatus.UnderReview],
            [ClaimStatus.UnderReview] = [ClaimStatus.InformationRequired, ClaimStatus.Assessment],
            [ClaimStatus.InformationRequired] = [ClaimStatus.UnderReview],
            [ClaimStatus.Assessment] = [ClaimStatus.InformationRequired, ClaimStatus.Approved, ClaimStatus.Rejected],
            [ClaimStatus.Approved] = [ClaimStatus.Settled],
            [ClaimStatus.Rejected] = [],
            [ClaimStatus.Settled] = []
        };

    /// <summary>Statuses that still need work from a claims officer or the claimant.</summary>
    public static readonly ClaimStatus[] ActiveStatuses =
    [
        ClaimStatus.Submitted,
        ClaimStatus.UnderReview,
        ClaimStatus.InformationRequired,
        ClaimStatus.Assessment
    ];

    public static bool CanTransition(ClaimStatus from, ClaimStatus to) =>
        Allowed.TryGetValue(from, out var targets) && targets.Contains(to);

    public static IReadOnlyList<ClaimStatus> NextStatuses(ClaimStatus from) =>
        Allowed.TryGetValue(from, out var targets) ? targets : [];

    public static bool IsActive(ClaimStatus status) => ActiveStatuses.Contains(status);
}
