using Claims.Application.Claims.Dtos;
using Claims.Application.Common.Interfaces;
using Claims.Application.Common.Security;
using Claims.Domain.Claims;

namespace Claims.Application.Claims;

/// <summary>Explicit mapping. No AutoMapper: the shapes are small and mapping stays readable.</summary>
public static class ClaimMapping
{
    public static ClaimSummaryDto ToSummary(Claim claim, IReadOnlyDictionary<Guid, string> names) => new(
        claim.Id,
        claim.ClaimNumber,
        claim.ClaimantId,
        NameOf(names, claim.ClaimantId),
        claim.Market,
        claim.ClaimType,
        claim.Status,
        claim.IncidentDateUtc,
        claim.EstimatedLoss,
        claim.ApprovedAmount,
        claim.AssignedOfficerId,
        claim.AssignedOfficerId is null ? null : NameOf(names, claim.AssignedOfficerId.Value),
        claim.CreatedAtUtc,
        claim.UpdatedAtUtc);

    public static ClaimDetailDto ToDetail(
        Claim claim,
        IReadOnlyDictionary<Guid, string> names,
        ICurrentUser user) => new(
        claim.Id,
        claim.ClaimNumber,
        claim.ClaimantId,
        NameOf(names, claim.ClaimantId),
        claim.Market,
        claim.ClaimType,
        claim.Status,
        claim.IncidentDateUtc,
        claim.Description,
        claim.Location,
        claim.EstimatedLoss,
        claim.ApprovedAmount,
        claim.SettlementAmount,
        claim.SettlementDateUtc,
        claim.AssignedOfficerId,
        claim.AssignedOfficerId is null ? null : NameOf(names, claim.AssignedOfficerId.Value),
        claim.CreatedAtUtc,
        claim.UpdatedAtUtc,
        Convert.ToBase64String(claim.RowVersion ?? []),
        ClaimActionPolicy.AllowedActions(claim, user),
        claim.StatusHistory
            .OrderBy(h => h.ChangedAtUtc)
            .Select(h => new ClaimStatusHistoryDto(
                h.FromStatus, h.ToStatus, h.ChangedById, NameOf(names, h.ChangedById), h.ChangedAtUtc, h.Remarks))
            .ToList(),
        claim.Documents
            .OrderByDescending(d => d.UploadedAtUtc)
            .Select(d => new ClaimDocumentDto(
                d.Id, d.FileName, d.ContentType, d.SizeBytes, d.UploadedById, NameOf(names, d.UploadedById), d.UploadedAtUtc))
            .ToList(),
        claim.Assessments
            .OrderByDescending(a => a.AssessedAtUtc)
            .Select(a => new ClaimAssessmentDto(
                a.Id, a.OfficerId, NameOf(names, a.OfficerId), a.DamageDescription, a.AssessedAmount,
                a.Recommendation, a.Remarks, a.AssessedAtUtc))
            .ToList(),
        claim.Decisions
            .OrderByDescending(d => d.DecidedAtUtc)
            .Select(d => new ClaimDecisionDto(
                d.Id, d.OfficerId, NameOf(names, d.OfficerId), d.DecisionType, d.ApprovedAmount, d.Remarks, d.DecidedAtUtc))
            .ToList(),
        claim.InformationRequests
            .OrderByDescending(r => r.RequestedAtUtc)
            .Select(r => new InformationRequestDto(
                r.Id, r.Question, r.RequestedById, NameOf(names, r.RequestedById), r.RequestedAtUtc,
                r.Response, r.RespondedAtUtc, r.Status))
            .ToList());

    private static string NameOf(IReadOnlyDictionary<Guid, string> names, Guid id) =>
        names.TryGetValue(id, out var name) ? name : "Unknown user";
}
