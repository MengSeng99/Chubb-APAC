using Claims.Application.Common.Interfaces;
using Claims.Domain.Claims;
using Claims.Domain.Enums;

namespace Claims.Application.Common.Security;

/// <summary>
/// Central authorization rules for claim data. The API derives the caller from the JWT,
/// then every handler calls these rules before touching a claim.
/// </summary>
public static class ClaimAccessRules
{
    public static bool CanView(Claim claim, ICurrentUser user)
    {
        if (!user.IsAuthenticated)
        {
            return false;
        }

        return user.Role switch
        {
            UserRole.Manager => true,
            UserRole.Claimant => claim.ClaimantId == user.UserId,
            UserRole.ClaimsOfficer => claim.AssignedOfficerId == user.UserId
                                      || (user.Market is not null && claim.Market == user.Market),
            _ => false
        };
    }

    /// <summary>Workflow actions belong to the assigned officer or a manager.</summary>
    public static bool CanManageWorkflow(Claim claim, ICurrentUser user) =>
        user.IsAuthenticated
        && (user.Role == UserRole.Manager
            || (user.Role == UserRole.ClaimsOfficer && claim.AssignedOfficerId == user.UserId));

    /// <summary>Officers may pick up an unassigned claim in their market, or hand a claim to themselves.</summary>
    public static bool CanAssign(Claim claim, ICurrentUser user, Guid targetOfficerId)
    {
        if (!user.IsAuthenticated)
        {
            return false;
        }

        if (user.Role == UserRole.Manager)
        {
            return true;
        }

        if (user.Role != UserRole.ClaimsOfficer)
        {
            return false;
        }

        if (targetOfficerId != user.UserId)
        {
            return false;
        }

        if (user.Market is null || claim.Market != user.Market)
        {
            return false;
        }

        return claim.AssignedOfficerId is null || claim.AssignedOfficerId == user.UserId;
    }

    public static bool CanUploadDocument(Claim claim, ICurrentUser user) =>
        CanView(claim, user) && claim.Status is not (ClaimStatus.Rejected or ClaimStatus.Settled);

    public static bool CanRespondToInformation(Claim claim, ICurrentUser user) =>
        user.IsAuthenticated && user.Role == UserRole.Claimant && claim.ClaimantId == user.UserId;
}

/// <summary>Actions the current UI should offer. The API still validates every request.</summary>
public static class ClaimActionPolicy
{
    public static IReadOnlyList<string> AllowedActions(Claim claim, ICurrentUser user)
    {
        var actions = new List<string>();

        if (!ClaimAccessRules.CanView(claim, user))
        {
            return actions;
        }

        if (ClaimAccessRules.CanAssign(claim, user, user.UserId)
            && claim.AssignedOfficerId != user.UserId
            && claim.Status is not (ClaimStatus.Rejected or ClaimStatus.Settled))
        {
            actions.Add("assign");
        }

        if (ClaimAccessRules.CanManageWorkflow(claim, user))
        {
            if (claim.Status is ClaimStatus.UnderReview or ClaimStatus.Assessment)
            {
                actions.Add("request-information");
            }

            if (claim.Status is ClaimStatus.UnderReview or ClaimStatus.Assessment)
            {
                actions.Add("assessment");
            }

            if (claim.Status == ClaimStatus.Assessment)
            {
                actions.Add("decision");
            }

            if (claim.Status == ClaimStatus.Approved)
            {
                actions.Add("settlement");
            }
        }

        if (claim.Status != ClaimStatus.Settled && claim.Status != ClaimStatus.Rejected)
        {
            actions.Add("upload-document");
        }

        if (ClaimAccessRules.CanRespondToInformation(claim, user)
            && claim.InformationRequests.Any(r => r.Status == InformationRequestStatus.Pending))
        {
            actions.Add("respond-information");
        }

        return actions;
    }
}
